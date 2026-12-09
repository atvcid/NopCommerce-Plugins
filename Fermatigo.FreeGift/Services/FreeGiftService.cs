using System.Text.Json;
using Fermatigo.FreeGift.Domain;
using Fermatigo.FreeGift.Models;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Seo;

namespace Fermatigo.FreeGift.Services;

public class FreeGiftService
{
    public const string GIFT_ATTR_KEY = "FmFreeGift";

    /// <summary>
    /// Store scope for the gift marker GenericAttribute.
    /// MUSÍ být stejné při zápisu i čtení — IGenericAttributeService filtruje podle StoreId,
    /// takže marker uložený s StoreId=1 se při čtení s výchozím StoreId=0 NIKDY nenajde.
    /// Marker je vlastnost konkrétního cart line (ten už svůj StoreId nese sám), proto 0 = store-agnostic.
    /// </summary>
    private const int GIFT_ATTR_STORE_ID = 0;

    /// <summary>Zákazník smí získat vždy jen 1 ks dárku.</summary>
    public const int GIFT_QUANTITY = 1;

    // Zámek na zákazníka: souběžné synchronizace téhož košíku jdou po sobě (jinak by se dárek
    // přidal dvakrát). Záznam se po uvolnění posledním čekajícím maže, slovník tedy neroste.
    private sealed class CustomerLock
    {
        public readonly SemaphoreSlim Semaphore = new(1, 1);
        public int Users;
    }
    private static readonly Dictionary<int, CustomerLock> _customerLocks = new();

    /// <summary>
    /// Právě probíhá synchronizace dárku v tomto toku volání. Synchronizace sama mění košík
    /// a tím vyvolává události košíku; posluchač událostí podle této značky pozná vlastní
    /// změny a znovu se nespouští.
    /// </summary>
    private static readonly AsyncLocal<bool> _inSync = new();
    public static bool InSync => _inSync.Value;

    private readonly FermatigoFreeGiftSettings _settings;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IOrderTotalCalculationService _orderTotalCalculationService;
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly IUrlRecordService _urlRecordService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IProductService _productService;
    private readonly IRepository<ShoppingCartItem> _sciRepo;
    private readonly ILocalizationService _localizationService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly ICurrencyService _currencyService;

    public FreeGiftService(
        FermatigoFreeGiftSettings settings,
        IShoppingCartService shoppingCartService,
        IOrderTotalCalculationService orderTotalCalculationService,
        IWorkContext workContext,
        IStoreContext storeContext,
        IUrlRecordService urlRecordService,
        IGenericAttributeService genericAttributeService,
        IProductService productService,
        IRepository<ShoppingCartItem> sciRepo,
        ILocalizationService localizationService,
        IPriceFormatter priceFormatter,
        ICurrencyService currencyService)
    {
        _settings = settings;
        _shoppingCartService = shoppingCartService;
        _orderTotalCalculationService = orderTotalCalculationService;
        _workContext = workContext;
        _storeContext = storeContext;
        _urlRecordService = urlRecordService;
        _genericAttributeService = genericAttributeService;
        _productService = productService;
        _sciRepo = sciRepo;
        _localizationService = localizationService;
        _priceFormatter = priceFormatter;
        _currencyService = currencyService;
    }

    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    private static List<GiftTier> ParseTiers(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<GiftTier>();
        try
        {
            var list = JsonSerializer.Deserialize<List<GiftTier>>(json, JsonOpts) ?? new List<GiftTier>();
            return list.OrderBy(t => t.Threshold).ToList();
        }
        catch
        {
            return new List<GiftTier>();
        }
    }

    /// <summary>Úrovně pro konkrétní jazyk; prázdné nebo nečitelné nastavení spadne zpět na výchozí.</summary>
    public List<GiftTier> GetTiersForLanguage(string languageCode)
    {
        if (!string.IsNullOrWhiteSpace(languageCode) && !string.IsNullOrWhiteSpace(_settings.TiersJsonByLanguage))
        {
            try
            {
                var map = JsonSerializer.Deserialize<Dictionary<string, List<GiftTier>>>(
                    _settings.TiersJsonByLanguage, JsonOpts);
                if (map != null)
                {
                    var hit = map.FirstOrDefault(kv =>
                        string.Equals(kv.Key, languageCode, StringComparison.OrdinalIgnoreCase));
                    if (hit.Value is { Count: > 0 })
                        return hit.Value.OrderBy(t => t.Threshold).ToList();
                }
            }
            catch
            {
                // Poškozený JSON pro jeden jazyk nesmí shodit celý banner — spadneme na výchozí.
            }
        }
        return ParseTiers(_settings.TiersJson);
    }

    /// <summary>Úrovně pro jazyk, ve kterém zákazník právě prohlíží web.</summary>
    public async Task<List<GiftTier>> GetTiersAsync()
    {
        var lang = await _workContext.GetWorkingLanguageAsync();
        return GetTiersForLanguage(TwoLetterCode(lang?.LanguageCulture, lang?.UniqueSeoCode));
    }

    /// <summary>
    /// ID všech dárkových produktů ze všech úrovní (výchozích i jazykových). Dárkový produkt se
    /// nedá koupit samostatně, v košíku smí být jen jako řádek označený pluginem.
    /// </summary>
    public HashSet<int> GetAllGiftProductIds() => GetAllGiftProductIds(_settings);

    /// <summary>Stejné jako <see cref="GetAllGiftProductIds()"/>, pro služby, které FreeGiftService nemají.</summary>
    public static HashSet<int> GetAllGiftProductIds(FermatigoFreeGiftSettings settings)
    {
        var _settings = settings;
        var ids = new HashSet<int>();
        foreach (var t in ParseTiers(_settings.TiersJson))
            if (t.ProductId > 0) ids.Add(t.ProductId);

        if (!string.IsNullOrWhiteSpace(_settings.TiersJsonByLanguage))
        {
            try
            {
                var map = JsonSerializer.Deserialize<Dictionary<string, List<GiftTier>>>(
                    _settings.TiersJsonByLanguage, JsonOpts);
                if (map != null)
                    foreach (var list in map.Values)
                        if (list != null)
                            foreach (var t in list)
                                if (t.ProductId > 0) ids.Add(t.ProductId);
            }
            catch
            {
                // Poškozené jazykové nastavení: zůstanou ID z výchozích úrovní.
            }
        }
        return ids;
    }

    /// <summary>Z "cs-CZ" i z případného SEO kódu udělá "cs".</summary>
    internal static string TwoLetterCode(string? culture, string? seoCode)
    {
        if (!string.IsNullOrWhiteSpace(seoCode)) return seoCode.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(culture)) return string.Empty;
        var c = culture.Trim();
        var dash = c.IndexOf('-');
        return (dash > 0 ? c[..dash] : c).ToLowerInvariant();
    }

    #region Gift marker (GenericAttribute) — jednotný přístup

    /// <summary>
    /// Zjistí, zda je cart line označený jako dárek.
    /// Čte primárně GIFT_ATTR_STORE_ID (0). Pro zpětnou kompatibilitu čte i legacy scope (aktuální store),
    /// kam markery zapisovaly verze ≤ 1.4.2 — díky tomu se stará data samo-opraví místo aby se ignorovala.
    /// </summary>
    public async Task<bool> IsGiftAsync(ShoppingCartItem item, int legacyStoreId)
    {
        if (await _genericAttributeService.GetAttributeAsync<bool>(item, GIFT_ATTR_KEY, GIFT_ATTR_STORE_ID))
            return true;

        if (legacyStoreId != GIFT_ATTR_STORE_ID &&
            await _genericAttributeService.GetAttributeAsync<bool>(item, GIFT_ATTR_KEY, legacyStoreId))
        {
            // Legacy marker nalezen → přepiš do jednotného scope, ať se příště najde napoprvé
            await _genericAttributeService.SaveAttributeAsync(item, GIFT_ATTR_KEY, true, GIFT_ATTR_STORE_ID);
            return true;
        }

        return false;
    }

    private async Task MarkAsGiftAsync(ShoppingCartItem item)
    {
        await _genericAttributeService.SaveAttributeAsync(item, GIFT_ATTR_KEY, true, GIFT_ATTR_STORE_ID);
    }

    #endregion

    private async Task<string> BuildProductUrlAsync(int productId)
    {
        if (productId <= 0) return string.Empty;
        try
        {
            var slug = await _urlRecordService.GetActiveSlugAsync(productId, nameof(Product), 0);
            return string.IsNullOrEmpty(slug) ? string.Empty : "/" + slug;
        }
        catch { return string.Empty; }
    }

    public async Task<GiftStatusModel> GetStatusAsync()
    {
        if (!_settings.Enabled)
            return new GiftStatusModel { Enabled = false };

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer,
            ShoppingCartType.ShoppingCart, store.Id);

        var giftIds = new HashSet<int>();
        foreach (var item in cart)
            if (await IsGiftAsync(item, store.Id))
                giftIds.Add(item.Id);

        // Do částky pro nárok se nepočítá dárek ani dárkový produkt vložený mimo plugin
        // (ten synchronizace z košíku odebere), jinak by si dárek "zaplatil" nárok sám.
        var giftProductIds = GetAllGiftProductIds();
        var nonGiftCart = cart
            .Where(ci => !giftIds.Contains(ci.Id) && !giftProductIds.Contains(ci.ProductId))
            .ToList();
        var subtotal = await CalculateSubtotalAsync(nonGiftCart);

        var language = await _workContext.GetWorkingLanguageAsync();
        var languageCode = TwoLetterCode(language?.LanguageCulture, language?.UniqueSeoCode);
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var tiers = await ToPrimaryCurrencyAsync(GetTiersForLanguage(languageCode));
        var result = new GiftStatusModel
        {
            Enabled = true,
            Subtotal = subtotal,
            LanguageCode = languageCode,
            Currency = currency?.CurrencyCode ?? string.Empty,
            SubtotalFormatted = await FormatAsync(subtotal),
            Texts = await LoadTextsAsync()
        };

        foreach (var t in tiers)
        {
            result.Tiers.Add(new GiftStatusModel.GiftInfo
            {
                Threshold = t.Threshold,
                ThresholdFormatted = await FormatAsync(t.Threshold),
                ProductId = t.ProductId,
                Label = t.Label,
                Url = await BuildProductUrlAsync(t.ProductId)
            });
        }

        GiftTier? current = null;
        GiftTier? next = null;
        foreach (var t in tiers)
        {
            if (subtotal >= t.Threshold) current = t;
            else { next = t; break; }
        }

        if (current != null)
        {
            result.Current = new GiftStatusModel.GiftInfo
            {
                Threshold = current.Threshold,
                ThresholdFormatted = await FormatAsync(current.Threshold),
                ProductId = current.ProductId,
                Label = current.Label,
                Url = await BuildProductUrlAsync(current.ProductId)
            };
        }
        if (next != null)
        {
            result.Next = new GiftStatusModel.GiftInfo
            {
                Threshold = next.Threshold,
                ThresholdFormatted = await FormatAsync(next.Threshold),
                ProductId = next.ProductId,
                Label = next.Label,
                Url = await BuildProductUrlAsync(next.ProductId)
            };
            result.Missing = Math.Max(0m, next.Threshold - subtotal);
            result.MissingFormatted = await FormatAsync(result.Missing);
            var lower = current?.Threshold ?? 0m;
            var span = next.Threshold - lower;
            result.Percent = span > 0 ? (int)Math.Clamp(((subtotal - lower) / span) * 100m, 0, 100) : 0;
        }

        result.GiftCartItemIds = giftIds.ToList();
        result.CartItemIds = cart.Select(ci => ci.Id).ToList();
        return result;
    }

    /// <summary>
    /// 2.3.1: prahy zadané v jiné měně (GiftTier.Currency) přepočte do hlavní měny obchodu, ve které
    /// je mezisoučet košíku. Dřív se např. slovenský práh 60 (myšleno EUR) porovnal jako 60 Kč.
    /// Neznámá měna úroveň vyřadí, aby se dárek nedal získat za zlomek částky.
    /// </summary>
    private async Task<List<GiftTier>> ToPrimaryCurrencyAsync(List<GiftTier> tiers)
    {
        var list = new List<GiftTier>(tiers.Count);
        foreach (var t in tiers)
        {
            if (string.IsNullOrWhiteSpace(t.Currency))
            {
                list.Add(t);
                continue;
            }
            var mena = await _currencyService.GetCurrencyByCodeAsync(t.Currency.Trim());
            if (mena == null)
                continue;
            list.Add(new GiftTier
            {
                Threshold = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(t.Threshold, mena),
                ProductId = t.ProductId,
                Label = t.Label
            });
        }
        return list.OrderBy(t => t.Threshold).ToList();
    }

    /// <summary>
    /// Naformátuje částku v měně a jazyce, které má zákazník právě zvolené. Úrovně i mezisoučet jsou
    /// v hlavní měně obchodu, pro zobrazení se proto přepočítají kurzem zvolené měny (1 500 Kč se
    /// v eurech ukáže jako 61 €, ne jako 1 500 €).
    /// </summary>
    private async Task<string> FormatAsync(decimal amount)
    {
        try
        {
            var mena = await _workContext.GetWorkingCurrencyAsync();
            var prepocet = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(amount, mena);
            return StripZeroDecimals(await _priceFormatter.FormatPriceAsync(prepocet, true, mena));
        }
        catch
        {
            // Formátování nesmí shodit celý banner.
            return Math.Round(amount).ToString("0");
        }
    }

    /// <summary>
    /// Odstraní nulové desetiny ("1 500,00 Kč" → "1 500 Kč").
    /// Úrovně bývají celé částky a na ose je popisek pod ikonou — každý znak navíc ji zbytečně
    /// roztahuje. Nenulové desetiny (1 500,50) zůstávají nedotčené.
    /// </summary>
    internal static string StripZeroDecimals(string formatted)
    {
        return string.IsNullOrEmpty(formatted)
            ? formatted
            : ZeroDecimalsRegex.Replace(formatted, string.Empty);
    }

    private static readonly System.Text.RegularExpressions.Regex ZeroDecimalsRegex =
        new(@"(?<=\d)[.,]00(?!\d)", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Načte texty pro frontend v jazyce zákazníka.</summary>
    private async Task<GiftStatusModel.TextsModel> LoadTextsAsync()
    {
        return new GiftStatusModel.TextsModel
        {
            BannerTitle    = await _localizationService.GetResourceAsync(TextKeys.BannerTitle),
            Missing        = await _localizationService.GetResourceAsync(TextKeys.Missing),
            HighestReached = await _localizationService.GetResourceAsync(TextKeys.HighestReached),
            AddProducts    = await _localizationService.GetResourceAsync(TextKeys.AddProducts),
            GiftBadge      = await _localizationService.GetResourceAsync(TextKeys.GiftBadge)
        };
    }

    /// <summary>Klíče textů pro frontend — sdílené s instalací pluginu, ať se nerozejdou.</summary>
    public static class TextKeys
    {
        private const string P = "Plugins.Fermatigo.FreeGift.Public.";
        public const string BannerTitle    = P + "BannerTitle";
        public const string Missing        = P + "Missing";
        public const string HighestReached = P + "HighestReached";
        public const string AddProducts    = P + "AddProducts";
        public const string GiftBadge      = P + "GiftBadge";
        public const string NotForSale     = P + "NotForSale";
    }

    private async Task<decimal> CalculateSubtotalAsync(IList<ShoppingCartItem> cart)
    {
        if (cart == null || cart.Count == 0) return 0m;
        var subtotalResult = await _orderTotalCalculationService.GetShoppingCartSubTotalAsync(cart, false);
        return subtotalResult.subTotalWithoutDiscount;
    }

    /// <summary>
    /// Zajistí, že košík obsahuje PRÁVĚ JEDEN dárkový řádek o množství 1 ks, odpovídající nejvyšší
    /// dosažené úrovni. Nižší/neplatné dárky odstraní. Vrací aktualizovaný stav.
    /// </summary>
    public async Task<GiftStatusModel> SyncCartAsync()
    {
        if (!_settings.Enabled) return await GetStatusAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();

        // Volání zevnitř běžící synchronizace (přes události košíku) nic nedělá.
        if (_inSync.Value) return await GetStatusAsync();

        CustomerLock entry;
        lock (_customerLocks)
        {
            if (!_customerLocks.TryGetValue(customer.Id, out entry!))
                _customerLocks[customer.Id] = entry = new CustomerLock();
            entry.Users++;
        }

        await entry.Semaphore.WaitAsync();
        _inSync.Value = true;
        try
        {
            return await SyncCartCoreAsync(customer);
        }
        finally
        {
            _inSync.Value = false;
            entry.Semaphore.Release();
            lock (_customerLocks)
            {
                if (--entry.Users == 0)
                    _customerLocks.Remove(customer.Id);
            }
        }
    }

    private async Task<GiftStatusModel> SyncCartCoreAsync(Nop.Core.Domain.Customers.Customer customer)
    {
        var addWarnings = new List<string>();
        var status = await GetStatusAsync();
        if (!_settings.AutoAddToCart)
        {
            status.AddWarnings.Add("AutoAddToCart je vypnuto v nastavení pluginu.");
            return status;
        }

        var store = await _storeContext.GetCurrentStoreAsync();
        var targetProductId = status.Current?.ProductId ?? 0;

        async Task<List<(ShoppingCartItem item, bool isGift)>> LoadAsync()
        {
            var c = await _shoppingCartService.GetShoppingCartAsync(customer,
                ShoppingCartType.ShoppingCart, store.Id);
            var list = new List<(ShoppingCartItem, bool)>();
            foreach (var it in c)
                list.Add((it, await IsGiftAsync(it, store.Id)));
            return list;
        }

        // ── 1) Odstranit dárkové řádky, které neodpovídají aktuálnímu (nejvyššímu) cíli,
        //       a dárkové produkty vložené mimo plugin ──
        //    Dárkový produkt se nedá koupit samostatně. Řádek bez značky pluginu (přidaný přímo
        //    z adresy produktu, nebo přenesený při přihlášení z košíku hosta, kdy se značka
        //    ztratí) proto odebíráme vždy; má-li zákazník nárok, krok 3 vloží dárek znovu
        //    jako označený řádek.
        var giftProductIds = GetAllGiftProductIds();
        var cart = await LoadAsync();
        foreach (var (item, isGift) in cart.ToList())
        {
            var mimoPlugin = !isGift && giftProductIds.Contains(item.ProductId);
            var neplatnyDarek = isGift && (targetProductId == 0 || item.ProductId != targetProductId);
            if (mimoPlugin || neplatnyDarek)
                await _shoppingCartService.DeleteShoppingCartItemAsync(item, resetCheckoutData: false);
        }

        // ── 2) Dedup: ponechat max JEDEN dárkový řádek pro aktuální cíl, s množstvím 1 ks ──
        cart = await LoadAsync();
        var giftLines = cart
            .Where(x => x.isGift && x.item.ProductId == targetProductId)
            .OrderBy(x => x.item.Id)
            .ToList();

        if (giftLines.Count > 1)
        {
            // Nejstarší zůstává, zbytek pryč
            foreach (var (item, _) in giftLines.Skip(1))
                await _shoppingCartService.DeleteShoppingCartItemAsync(item, resetCheckoutData: false);
            cart = await LoadAsync();
            giftLines = cart
                .Where(x => x.isGift && x.item.ProductId == targetProductId)
                .OrderBy(x => x.item.Id)
                .ToList();
        }

        // Vynutit 1 ks — zákazník získá vždy pouze jeden kus dárku
        var existingGift = giftLines.FirstOrDefault().item;
        if (existingGift != null && existingGift.Quantity != GIFT_QUANTITY)
        {
            existingGift.Quantity = GIFT_QUANTITY;
            existingGift.UpdatedOnUtc = DateTime.UtcNow;
            await _sciRepo.UpdateAsync(existingGift, publishEvent: true);
        }

        // ── 2b) Dárek, který by neprošel kontrolou košíku (došel sklad, skončila dostupnost,
        //        omezení na obchod nebo roli), v košíku nesmí zůstat: jádro při odeslání objednávky
        //        každý řádek znovu ověřuje a kvůli dárku by odmítlo celou objednávku. ──
        if (existingGift != null)
        {
            var giftProduct = await _productService.GetProductByIdAsync(existingGift.ProductId);
            var problems = giftProduct == null
                ? new List<string> { $"Dárkový produkt ID {existingGift.ProductId} nenalezen." }
                : (await GiftCartWarningsAsync(customer, giftProduct, store.Id, existingGift.Id)).ToList();
            if (problems.Count > 0)
            {
                await _shoppingCartService.DeleteShoppingCartItemAsync(existingGift, resetCheckoutData: false);
                addWarnings.AddRange(problems);
                var blockedStatus = await GetStatusAsync();
                blockedStatus.AddWarnings = addWarnings;
                return blockedStatus;
            }
        }

        // ── 3) Přidat dárek, pokud žádný označený řádek neexistuje ──
        if (targetProductId > 0 && existingGift == null)
        {
            var product = await _productService.GetProductByIdAsync(targetProductId);
            IList<string> cartWarnings = new List<string>();
            if (product != null && !product.Deleted && product.Published)
                cartWarnings = await GiftCartWarningsAsync(customer, product, store.Id, 0);
            if (product == null) addWarnings.Add($"Dárkový produkt ID {targetProductId} nenalezen.");
            else if (product.Deleted) addWarnings.Add($"Dárkový produkt '{product.Name}' je smazán.");
            else if (!product.Published) addWarnings.Add($"Dárkový produkt '{product.Name}' není publikován.");
            else if (cartWarnings.Count > 0)
            {
                // dárek teď nejde dát do košíku (typicky došel sklad): nevkládat, zákazník objedná bez něj
                foreach (var w in cartWarnings)
                    addWarnings.Add($"Dárkový produkt '{product.Name}': {w}");
            }
            else
            {
                // Přímý insert do repository — obchází slučovací logiku AddToCartAsync, takže dárek
                // vznikne jako samostatný řádek i když má zákazník stejný produkt už v košíku.
                var now = DateTime.UtcNow;
                var newItem = new ShoppingCartItem
                {
                    StoreId = store.Id,
                    ShoppingCartTypeId = (int)ShoppingCartType.ShoppingCart,
                    CustomerId = customer.Id,
                    ProductId = product.Id,
                    AttributesXml = string.Empty,
                    CustomerEnteredPrice = 0m,
                    Quantity = GIFT_QUANTITY,
                    RentalStartDateUtc = null,
                    RentalEndDateUtc = null,
                    CreatedOnUtc = now,
                    UpdatedOnUtc = now
                };
                await _sciRepo.InsertAsync(newItem, publishEvent: true);
                await MarkAsGiftAsync(newItem);
            }
        }

        var finalStatus = await GetStatusAsync();
        finalStatus.AddWarnings = addWarnings;
        return finalStatus;
    }

    /// <summary>
    /// Varování, která by jádro nopCommerce vrátilo pro dárkový řádek (sklad, dostupnost, omezení
    /// na obchod a roli, povinné atributy). Prázdný seznam = dárek smí být v košíku.
    /// </summary>
    private async Task<IList<string>> GiftCartWarningsAsync(Customer customer, Product product, int storeId, int shoppingCartItemId)
    {
        return await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, ShoppingCartType.ShoppingCart,
            product, storeId, string.Empty, 0m, null, null, GIFT_QUANTITY,
            addRequiredProducts: false, shoppingCartItemId: shoppingCartItemId);
    }
}
