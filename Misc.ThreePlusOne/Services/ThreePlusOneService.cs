using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Misc.ThreePlusOne.Domain;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Orders;
using Nop.Services.Tax;

namespace Nop.Plugin.Misc.ThreePlusOne.Services;

/// <summary>
/// Výpočet akce "3+1 zdarma – zdarma je nejlevnější kus".
///
/// Klíčová vlastnost: pořadí kusů (kdo je "nejlevnější") se určuje podle ceny PŘED
/// kuponovou slevou. Uplatnění kuponu tedy nikdy nezmění, který kus jde zdarma,
/// a zákazník o hodnotu kuponu nepřijde.
/// </summary>
public partial class ThreePlusOneService : IThreePlusOneService
{
    #region Fields

    protected readonly ICategoryService _categoryService;
    protected readonly ICustomerService _customerService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IProductService _productService;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IStoreContext _storeContext;
    protected readonly ITaxService _taxService;
    protected readonly IWorkContext _workContext;
    protected readonly ThreePlusOneSettings _settings;

    #endregion

    #region Ctor

    public ThreePlusOneService(ICategoryService categoryService,
        ICustomerService customerService,
        IGenericAttributeService genericAttributeService,
        IProductService productService,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        ITaxService taxService,
        IWorkContext workContext,
        ThreePlusOneSettings settings)
    {
        _categoryService = categoryService;
        _customerService = customerService;
        _genericAttributeService = genericAttributeService;
        _productService = productService;
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _taxService = taxService;
        _workContext = workContext;
        _settings = settings;
    }

    #endregion

    #region Nested

    /// <summary>
    /// Kolik kusů nejvýš se předává do vizuálu naplnění (víc slotů se nikdy nekreslí)
    /// </summary>
    protected const int MAX_VISUAL_UNITS = 64;

    /// <summary>
    /// Výsledky výpočtu v rámci jednoho požadavku (služba žije po dobu požadavku).
    /// Souhrn košíku se během jedné stránky počítá několikrát, výpočet 3+1 stačí jednou.
    /// </summary>
    protected readonly Dictionary<string, ThreePlusOneResult> _requestCache = new();

    /// <summary>
    /// Jeden řádek košíku v akci. Všechny kusy řádku mají stejnou cenu, proto se počítá
    /// po řádcích s množstvím a ne po jednotlivých kusech (10 000 kusů = jeden záznam).
    /// </summary>
    protected class CartUnit
    {
        public int Quantity { get; set; }

        /// <summary>2.11.0: řádek košíku (ShoppingCartItem.Id), aby šablona označila kus zdarma</summary>
        public int CartItemId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        /// <summary>Cena, podle které se rozhoduje o pořadí (bez kuponu)</summary>
        public decimal RankPrice { get; set; }

        public decimal RankPriceExclTax { get; set; }
        public decimal RankPriceInclTax { get; set; }

        /// <summary>Cena, kterou zákazník za kus reálně platí (po všech slevách)</summary>
        public decimal PaidPriceExclTax { get; set; }
        public decimal PaidPriceInclTax { get; set; }
    }

    #endregion

    #region Utilities

    /// <summary>
    /// ID všech kategorií zapojených do akce (volitelně včetně podkategorií)
    /// </summary>
    protected virtual async Task<HashSet<int>> GetEligibleCategoryIdsAsync()
    {
        var result = new HashSet<int>();

        var rootIds = (_settings.CategoryIds ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(id => int.TryParse(id, out var parsed) ? parsed : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        foreach (var id in rootIds)
        {
            result.Add(id);

            if (!_settings.IncludeSubCategories)
                continue;

            foreach (var childId in await _categoryService.GetChildCategoryIdsAsync(id, showHidden: true))
                result.Add(childId);
        }

        return result;
    }

    /// <summary>
    /// Klíč výsledku: složení košíku, množství, čas poslední změny řádků a uplatněné kupony.
    /// Změní-li se cokoli z toho během požadavku (úprava košíku, zadání kuponu), počítá se znovu.
    /// </summary>
    protected virtual async Task<string> GetCacheKeyAsync(IList<ShoppingCartItem> cart, Customer customer)
    {
        var kupony = await _customerService.ParseAppliedDiscountCouponCodesAsync(customer);
        return customer.Id + "|" +
            string.Join(",", cart.Select(i => $"{i.Id}:{i.ProductId}:{i.Quantity}:{i.UpdatedOnUtc.Ticks}:{(i.AttributesXml ?? string.Empty).GetHashCode()}")) +
            "|" + string.Join(",", kupony ?? Array.Empty<string>());
    }

    /// <summary>
    /// Vybere řádky košíku zapojené do akce a ke každému spočítá rozhodovací i placenou cenu kusu
    /// </summary>
    /// <summary>
    /// Řádek vložený pluginem Fermatigo Free Gift jako dárek. Značka je atribut FmFreeGift
    /// u položky košíku (obchod 0, u starších verzí Id obchodu).
    /// </summary>
    protected virtual async Task<bool> IsFreeGiftLineAsync(ShoppingCartItem item)
    {
        if (item == null || item.Id <= 0)
            return false;
        if (await _genericAttributeService.GetAttributeAsync<bool>(item, "FmFreeGift", 0))
            return true;
        return item.StoreId > 0 && await _genericAttributeService.GetAttributeAsync<bool>(item, "FmFreeGift", item.StoreId);
    }

    protected virtual async Task<List<CartUnit>> GetEligibleUnitsAsync(IList<ShoppingCartItem> cart, Customer customer)
    {
        var units = new List<CartUnit>();
        var categoryIds = await GetEligibleCategoryIdsAsync();
        if (!categoryIds.Any())
            return units;

        foreach (var item in cart)
        {
            if (item.Quantity <= 0)
                continue;

            var product = await _productService.GetProductByIdAsync(item.ProductId);
            if (product == null)
                continue;

            //2.7.0: dárek z pluginu Fermatigo Free Gift (řádek se značkou FmFreeGift) do akce nepatří,
            //za cenu dárku (1 Kč) by jinak vyšel jako nejlevnější kus zdarma
            if (await IsFreeGiftLineAsync(item))
                continue;

            var productCategoryIds = (await _categoryService.GetProductCategoriesByProductIdAsync(product.Id, showHidden: true))
                .Select(pc => pc.CategoryId);
            if (!productCategoryIds.Any(categoryIds.Contains))
                continue;

            //jednotková cena bez jakýchkoli slev (čistý katalog / množstevní cena)
            var (unitPriceNoDiscounts, _, _) = await _shoppingCartService.GetUnitPriceAsync(item, includeDiscounts: false);

            //jednotková cena po všech slevách včetně případného kuponu
            var (unitPricePaid, _, appliedDiscounts) = await _shoppingCartService.GetUnitPriceAsync(item, includeDiscounts: true);

            //rozhodovací cena – nikdy nesmí být ovlivněná kuponem
            var rankPrice = _settings.RankingPriceMode switch
            {
                RankingPriceMode.WithoutAllDiscounts => unitPriceNoDiscounts,
                //trvalé katalogové akce (bez kuponu) se do rozhodovací ceny počítají,
                //jakmile je ale na produkt uplatněný kupon, vrátíme se ke katalogové ceně
                _ => appliedDiscounts.Any(d => d.RequiresCouponCode) ? unitPriceNoDiscounts : unitPricePaid
            };

            var (rankExclTax, _) = await _taxService.GetProductPriceAsync(product, rankPrice, false, customer);
            var (rankInclTax, _) = await _taxService.GetProductPriceAsync(product, rankPrice, true, customer);
            var (paidExclTax, _) = await _taxService.GetProductPriceAsync(product, unitPricePaid, false, customer);
            var (paidInclTax, _) = await _taxService.GetProductPriceAsync(product, unitPricePaid, true, customer);

            units.Add(new CartUnit
            {
                Quantity = item.Quantity,
                CartItemId = item.Id,
                ProductId = product.Id,
                ProductName = product.Name,
                RankPrice = rankPrice,
                RankPriceExclTax = rankExclTax,
                RankPriceInclTax = rankInclTax,
                PaidPriceExclTax = paidExclTax,
                PaidPriceInclTax = paidInclTax
            });
        }

        return units;
    }

    #endregion

    #region Methods

    public virtual async Task<ThreePlusOneResult> CalculateAsync(IList<ShoppingCartItem> cart)
    {
        var result = new ThreePlusOneResult();

        if (!_settings.IsEnabled || cart == null || !cart.Any())
            return result;

        var buyQty = Math.Max(1, _settings.BuyQuantity);
        var freeQty = Math.Max(1, _settings.FreeQuantity);
        var groupSize = buyQty + freeQty;

        var customer = await _customerService.GetShoppingCartCustomerAsync(cart);
        if (customer == null)
            return result;

        var cacheKey = await GetCacheKeyAsync(cart, customer);
        if (_requestCache.TryGetValue(cacheKey, out var cached))
            return cached;
        _requestCache[cacheKey] = result;

        var units = await GetEligibleUnitsAsync(cart, customer);
        var unitCount = units.Sum(u => u.Quantity);
        result.EligibleUnits = unitCount;
        result.GroupSize = groupSize;
        result.UnitsInCurrentGroup = unitCount == 0
            ? 0
            : unitCount % groupSize == 0 ? groupSize : unitCount % groupSize;

        //podklad pro vizuál: kusy v pořadí košíku, jen tolik, kolik se může vykreslit
        foreach (var u in units)
        {
            for (var i = 0; i < u.Quantity && result.Units.Count < MAX_VISUAL_UNITS; i++)
                result.Units.Add(new ThreePlusOneUnitInfo { ProductId = u.ProductId, ProductName = u.ProductName });
            if (result.Units.Count >= MAX_VISUAL_UNITS)
                break;
        }

        if (unitCount == 0)
            return result;

        //kolik kusů zdarma náleží
        var freeCount = unitCount / groupSize * freeQty;
        if (_settings.MaxFreeItemsPerOrder > 0)
            freeCount = Math.Min(freeCount, _settings.MaxFreeItemsPerOrder);

        //kolik kusů chybí do dalšího kusu zdarma
        var remainder = unitCount % groupSize;
        result.UnitsToNextFree = remainder == 0 ? 0 : groupSize - remainder;

        if (freeCount <= 0)
            return result;

        //akce se nekombinuje s kuponem
        if (_settings.CreditMode == CreditMode.NotCombinableWithCoupons)
        {
            var couponCodes = await _customerService.ParseAppliedDiscountCouponCodesAsync(customer);
            if (couponCodes?.Any() == true)
                return result;
        }

        //nejlevnější kusy podle rozhodovací (nekuponové) ceny: řádky seřadíme od nejlevnějšího
        //a kusy zdarma z nich odebíráme, dokud nějaké zbývají
        var paidPriceMode = _settings.CreditMode == CreditMode.PaidPrice;
        var creditExclTax = decimal.Zero;
        var creditInclTax = decimal.Zero;
        var freeNames = new List<string>();
        var freeLeft = freeCount;

        foreach (var u in units
                     .OrderBy(u => u.RankPriceExclTax)
                     .ThenBy(u => u.PaidPriceExclTax)
                     .ThenBy(u => u.ProductName))
        {
            if (freeLeft <= 0)
                break;

            var take = Math.Min(freeLeft, u.Quantity);
            freeLeft -= take;
            creditExclTax += take * (paidPriceMode ? u.PaidPriceExclTax : u.RankPriceExclTax);
            creditInclTax += take * (paidPriceMode ? u.PaidPriceInclTax : u.RankPriceInclTax);
            freeNames.Add(u.ProductName);
            result.FreeProductQuantities[u.ProductId] = (result.FreeProductQuantities.TryGetValue(u.ProductId, out var uz) ? uz : 0) + take;
            if (u.CartItemId > 0)
                result.FreeCartItemQuantities[u.CartItemId] = (result.FreeCartItemQuantities.TryGetValue(u.CartItemId, out var uk) ? uk : 0) + take;
        }

        //pojistka: nikdy neodečteme víc, než kolik zákazník za zapojené produkty reálně platí
        var maxCreditExclTax = units.Sum(u => u.Quantity * u.PaidPriceExclTax);
        var maxCreditInclTax = units.Sum(u => u.Quantity * u.PaidPriceInclTax);
        if (creditExclTax > maxCreditExclTax)
        {
            creditExclTax = maxCreditExclTax;
            creditInclTax = maxCreditInclTax;
        }

        result.FreeUnits = freeCount - freeLeft;
        result.DiscountAmountExclTax = Math.Max(decimal.Zero, creditExclTax);
        result.DiscountAmountInclTax = Math.Max(decimal.Zero, creditInclTax);
        result.FreeProductNames = freeNames;

        return result;
    }

    public virtual async Task<ThreePlusOneResult> CalculateForCustomerAsync(Customer customer)
    {
        if (!_settings.IsEnabled || customer == null)
            return new ThreePlusOneResult();

        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        return await CalculateAsync(cart);
    }

    public virtual async Task<bool> IsEligibleProductAsync(int productId)
    {
        if (!_settings.IsEnabled || productId <= 0)
            return false;

        var categoryIds = await GetEligibleCategoryIdsAsync();
        if (!categoryIds.Any())
            return false;

        var productCategoryIds = (await _categoryService.GetProductCategoriesByProductIdAsync(productId, showHidden: true))
            .Select(pc => pc.CategoryId);

        return productCategoryIds.Any(categoryIds.Contains);
    }

    #endregion
}
