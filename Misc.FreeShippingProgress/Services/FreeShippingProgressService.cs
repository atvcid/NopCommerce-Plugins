using System.Text.Json;
using System.Text.RegularExpressions;
using Nop.Core;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Tax;
using Nop.Services.Common;
using Nop.Services.Directory;
using Nop.Services.Orders;

namespace Nop.Plugin.Misc.FreeShippingProgress.Services;

public interface IFreeShippingProgressService
{
    Task<FreeShippingStatus> GetStatusAsync();
}

public record FreeShippingStatus(
    decimal CartTotal,
    decimal Threshold,
    decimal Remaining,
    int PercentComplete,
    bool IsAchieved,
    string CurrencySymbol,
    string CountryCode
);

public class FreeShippingProgressService : IFreeShippingProgressService
{
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IOrderTotalCalculationService _orderTotalCalculationService;
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly ICurrencyService _currencyService;
    private readonly ICountryService _countryService;
    private readonly IAddressService _addressService;
    private readonly FreeShippingProgressSettings _settings;

    public FreeShippingProgressService(
        IShoppingCartService shoppingCartService,
        IOrderTotalCalculationService orderTotalCalculationService,
        IWorkContext workContext,
        IStoreContext storeContext,
        ICurrencyService currencyService,
        ICountryService countryService,
        IAddressService addressService,
        FreeShippingProgressSettings settings)
    {
        _shoppingCartService = shoppingCartService;
        _orderTotalCalculationService = orderTotalCalculationService;
        _workContext = workContext;
        _storeContext = storeContext;
        _currencyService = currencyService;
        _countryService = countryService;
        _addressService = addressService;
        _settings = settings;
    }

    // Stav spočítaný v tomto požadavku (služba žije po dobu požadavku). Lišta se na stránce
    // vykresluje víckrát (hlavička, košík, detail), souhrn košíku stačí spočítat jednou.
    // Klíč hlídá změnu košíku uvnitř požadavku.
    private string? _statusKey;
    private FreeShippingStatus? _status;

    public async Task<FreeShippingStatus> GetStatusAsync()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store    = await _storeContext.GetCurrentStoreAsync();

        var cart = await _shoppingCartService.GetShoppingCartAsync(
            customer, ShoppingCartType.ShoppingCart, store.Id);

        var key = customer.Id + "|" + (await _workContext.GetWorkingCurrencyAsync())?.Id + "|" +
            string.Join(",", cart.Select(i => $"{i.Id}:{i.Quantity}:{i.UpdatedOnUtc.Ticks}"));
        if (_status != null && _statusKey == key)
            return _status;

        var countryCode = await GetCustomerCountryCodeAsync();
        var threshold   = await GetThresholdForCountryAsync(countryCode);
        var cartTotal   = await GetCartSubtotalAsync(cart);

        var currency      = await _workContext.GetWorkingCurrencyAsync();
        var currencySymbol = ResolveCurrencySymbol(currency);

        var remaining = Math.Max(0m, threshold - cartTotal);
        var pct = threshold > 0
            ? (int)Math.Min(100, Math.Round((cartTotal / threshold) * 100))
            : 100;

        // Práh i mezisoučet jsou v hlavní měně obchodu. Zákazník s jinou měnou uvidí zbývající částku
        // přepočtenou kurzem své měny, zaokrouhlenou nahoru na celé jednotky.
        var remainingShown = remaining <= 0 ? 0m
            : Math.Ceiling(await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(remaining, currency));

        _statusKey = key;
        return _status = new FreeShippingStatus(
            CartTotal:       cartTotal,
            Threshold:       threshold,
            Remaining:       remainingShown,
            PercentComplete: pct,
            IsAchieved:      remaining <= 0,
            CurrencySymbol:  currencySymbol,
            CountryCode:     countryCode
        );
    }

    /// <summary>
    /// Země zákazníka pro výběr hranice dopravy zdarma: doručovací adresa, jinak fakturační,
    /// jinak region jazyka webu (cs-CZ → CZ, lt-LT → LT). Bez země se použije výchozí práh.
    /// </summary>
    private async Task<string> GetCustomerCountryCodeAsync()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();

        foreach (var addressId in new[] { customer.ShippingAddressId, customer.BillingAddressId })
        {
            if (!addressId.HasValue)
                continue;
            var address = await _addressService.GetAddressByIdAsync(addressId.Value);
            if (address?.CountryId is int countryId && countryId > 0)
            {
                var country = await _countryService.GetCountryByIdAsync(countryId);
                if (!string.IsNullOrWhiteSpace(country?.TwoLetterIsoCode))
                    return country.TwoLetterIsoCode.ToUpperInvariant();
            }
        }

        var language = await _workContext.GetWorkingLanguageAsync();
        var culture = language?.LanguageCulture ?? string.Empty;
        var dash = culture.LastIndexOf('-');
        if (dash > 0 && dash < culture.Length - 1)
            return culture[(dash + 1)..].ToUpperInvariant();

        return string.Empty;
    }

    /// <summary>
    /// Hranice pro zemi přepočtená do hlavní měny obchodu (v ní je i mezisoučet košíku).
    /// Pravidlo dané země, jinak výchozí práh. Částka pravidla je v jeho měně.
    /// </summary>
    private async Task<decimal> GetThresholdForCountryAsync(string countryCode)
    {
        var rules = FreeShippingRule.Parse(_settings.ThresholdRulesJson, _settings.ThresholdsJson);
        var rule = rules.FirstOrDefault(r => r.Country == (countryCode ?? string.Empty).ToUpperInvariant());

        var amount = rule?.Amount ?? _settings.DefaultThreshold;
        var currencyCode = rule != null ? rule.Currency : (_settings.DefaultCurrencyCode ?? string.Empty);

        if (amount <= 0 || string.IsNullOrWhiteSpace(currencyCode))
            return amount;

        try
        {
            var currency = await _currencyService.GetCurrencyByCodeAsync(currencyCode);
            if (currency == null)
                return amount;
            return await _currencyService.ConvertToPrimaryStoreCurrencyAsync(amount, currency);
        }
        catch
        {
            return amount;
        }
    }

    /// <summary>
    /// Částka, se kterou se porovnává práh dopravy zdarma.
    ///
    /// Bere se stejné číslo, jaké zákazník vidí v souhrnu košíku: mezisoučet
    /// PO odečtení slev a ve stejném daňovém režimu, v jakém se mu zobrazují
    /// ceny. Dřív se počítalo ze součtu před slevami a natvrdo bez daně, takže
    /// se zákazníkovi u slevového kódu ukazovalo, že do dopravy zdarma dosáhl,
    /// i když po slevě na práh nedosáhl — a naopak u cen s daní hlásil plugin
    /// vyšší zbývající částku, než odpovídalo souhrnu.
    /// </summary>
    private async Task<decimal> GetCartSubtotalAsync(IList<ShoppingCartItem> cart)
    {
        if (!cart.Any())
            return 0m;

        var includingTax =
            await _workContext.GetTaxDisplayTypeAsync() == TaxDisplayType.IncludingTax;

        // nopCommerce 4.80 i 4.90: GetShoppingCartSubTotalAsync vrací 5-prvkový tuple,
        // čtvrtá položka je mezisoučet po slevách ze zboží.
        var (_, _, _, subTotalWithDiscount, _) =
            await _orderTotalCalculationService.GetShoppingCartSubTotalAsync(
                cart, includingTax);

        // Slevy nasazené na celkovou cenu objednávky (typ "order total") se do
        // mezisoučtu nepromítají, ačkoli je zákazník v souhrnu vidí. Celková
        // částka sama je tu k ničemu — dokud není známa doprava, vrací se null —
        // ale výše slevy se počítá vždy, takže si vezmeme aspoň ji.
        var (_, orderDiscount, _, _, _, _) =
            await _orderTotalCalculationService.GetShoppingCartTotalAsync(
                cart, usePaymentMethodAdditionalFee: false);

        if (orderDiscount > decimal.Zero)
        {
            // Sleva z celkové ceny se počítá bez daně. Pokud jsou ceny zobrazené
            // s daní, přepočítáme ji stejným poměrem, jaký mají oba mezisoučty.
            if (includingTax)
            {
                var (_, _, _, subTotalWithDiscountExclTax, _) =
                    await _orderTotalCalculationService.GetShoppingCartSubTotalAsync(
                        cart, includingTax: false);

                if (subTotalWithDiscountExclTax > decimal.Zero)
                    orderDiscount *= subTotalWithDiscount / subTotalWithDiscountExclTax;
            }

            subTotalWithDiscount -= orderDiscount;
        }

        return Math.Max(decimal.Zero, subTotalWithDiscount);
    }

    /// <summary>
    /// Symbol měny pro zobrazení zákazníkovi.
    ///
    /// Pořadí: vlastní formát nastavený obchodníkem → symbol podle národního prostředí měny →
    /// kód měny jako poslední možnost. Dřív se vracel rovnou kód, takže se u koruny zobrazovalo
    /// "CZK" místo "Kč"; přes národní prostředí vyjde správně i "zł", "Ft", "€" nebo "₽",
    /// což je podstatné, protože plugin umí prahy podle zemí.
    /// </summary>
    /// <summary>
    /// Znaky, kterými se v .NET zapisuje formát čísla: mřížky, nuly, oddělovače,
    /// procenta, zástupný symbol {0} i uvozovky kolem literálů. Co zbude, je text,
    /// který se má zobrazit — typicky symbol měny.
    /// </summary>
    private static readonly Regex FormatSpecifiersRegex =
        new(@"\{0\}|[#0.,;%‰\\'""]|[eE][+-]?0+", RegexOptions.Compiled);

    private static string ResolveCurrencySymbol(Currency currency)
    {
        if (currency is null)
            return string.Empty;

        // Vlastní formátování měny NENÍ symbol — je to formátovací předpis
        // v zápisu .NET, například "#,##0 Kč" pro cenu bez haléřů. Vytáhneme
        // z něj proto jen literální část; kdybychom vzali celý řetězec,
        // zobrazilo by se zákazníkovi "3990 #,##0 Kč".
        var custom = currency.CustomFormatting;
        if (!string.IsNullOrWhiteSpace(custom))
        {
            var literal = FormatSpecifiersRegex.Replace(custom, string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(literal))
                return literal;
        }

        if (!string.IsNullOrWhiteSpace(currency.DisplayLocale))
        {
            try
            {
                return new System.Globalization.RegionInfo(currency.DisplayLocale).CurrencySymbol;
            }
            catch (ArgumentException)
            {
                // Neznámé národní prostředí — spadneme na kód měny.
            }
        }

        return currency.CurrencyCode;
    }
}
