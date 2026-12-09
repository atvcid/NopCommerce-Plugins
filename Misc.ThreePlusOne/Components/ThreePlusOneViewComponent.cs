using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Misc.ThreePlusOne.Models;
using Nop.Plugin.Misc.ThreePlusOne.Services;
using Nop.Services.Catalog;
using Nop.Services.Directory;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Misc.ThreePlusOne.Components;

public class ThreePlusOneViewComponent : NopViewComponent
{
    private readonly IPriceFormatter _priceFormatter;
    private readonly IOrderTotalCalculationService _orderTotalCalculationService;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IStoreContext _storeContext;
    private readonly IThreePlusOneService _threePlusOneService;
    private readonly IWorkContext _workContext;
    private readonly ThreePlusOneSettings _settings;
    private readonly ICurrencyService _currencyService;

    public ThreePlusOneViewComponent(IOrderTotalCalculationService orderTotalCalculationService,
        IPriceFormatter priceFormatter,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        IThreePlusOneService threePlusOneService,
        IWorkContext workContext,
        ThreePlusOneSettings settings,
        ICurrencyService currencyService)
    {
        _orderTotalCalculationService = orderTotalCalculationService;
        _priceFormatter = priceFormatter;
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _threePlusOneService = threePlusOneService;
        _workContext = workContext;
        _settings = settings;
        _currencyService = currencyService;
    }

    private IViewComponentResult Render(ThreePlusOneWidgetModel model, string reason)
    {
        if (_settings.EmitDiagnostics)
            model.Diagnostics = $"3+1 | zona={reason}";

        return View("~/Plugins/Misc.ThreePlusOne/Views/ThreePlusOne/Default.cshtml", model);
    }

    /// <summary>Kolik skupin nejvýš vykreslíme, ať vizuál nepřeteče</summary>
    private const int MAX_ROWS = 4;

    /// <summary>
    /// Postaví vizuál po řádcích – každý řádek je jedna skupina "3 placené + 1 zdarma".
    /// Kusy se počítají po jednotlivých kusech, takže 4 ks jednoho produktu zaplní celý řádek.
    /// </summary>
    private static List<List<ThreePlusOneSlotModel>> BuildRows(ThreePlusOneResult result, int freeQuantity, out int hiddenGroups)
    {
        hiddenGroups = 0;
        var rows = new List<List<ThreePlusOneSlotModel>>();
        if (result.GroupSize <= 0)
            return rows;

        //aspoň jeden řádek, i když je košík na akci teprve rozjetý
        var groups = Math.Max(1, (int)Math.Ceiling(result.EligibleUnits / (double)result.GroupSize));
        if (groups > MAX_ROWS)
        {
            hiddenGroups = groups - MAX_ROWS;
            groups = MAX_ROWS;
        }

        //kolik skupin má nárok na kus zdarma (respektuje strop kusů zdarma na objednávku)
        var earnedRows = freeQuantity > 0 ? result.FreeUnits / freeQuantity : 0;

        for (var g = 0; g < groups; g++)
        {
            var row = new List<ThreePlusOneSlotModel>();

            for (var i = 0; i < result.GroupSize; i++)
            {
                var index = g * result.GroupSize + i;
                var isFreeSlot = i == result.GroupSize - 1;

                var slot = new ThreePlusOneSlotModel
                {
                    IsFreeSlot = isFreeSlot,
                    Filled = isFreeSlot
                        ? g < earnedRows
                        : index < result.EligibleUnits
                };

                if (slot.Filled && index < result.Units.Count)
                    slot.ProductName = result.Units[index].ProductName;

                row.Add(slot);
            }

            rows.Add(row);
        }

        return rows;
    }

    /// <summary>
    /// Dosáhl zákazník na dopravu zdarma? Primárně se ptáme nopu; vlastní hranice
    /// v nastavení pluginu je záložka pro případ, že práh drží jiný plugin.
    /// </summary>
    private async Task<bool> IsFreeShippingAchievedAsync(IList<ShoppingCartItem> cart)
    {
        if (!_settings.RewriteShippingRow || !cart.Any())
            return false;

        try
        {
            if (await _orderTotalCalculationService.IsFreeShippingAsync(cart))
                return true;

            if (_settings.FreeShippingThreshold <= decimal.Zero)
                return false;

            var (_, _, _, subTotalWithDiscount, _) = await _orderTotalCalculationService
                .GetShoppingCartSubTotalAsync(cart, true);

            return subTotalWithDiscount >= _settings.FreeShippingThreshold;
        }
        catch
        {
            //výpočet dopravy umí vyhodit výjimku, když není nakonfigurovaná žádná metoda –
            //v tom případě řádek prostě nepřepisujeme
            return false;
        }
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var model = new ThreePlusOneWidgetModel
        {
            BuyQuantity = Math.Max(1, _settings.BuyQuantity),
            FreeQuantity = Math.Max(1, _settings.FreeQuantity),
            AccentColor = _settings.AccentColor,
            FreeShippingLabel = _settings.FreeShippingLabel,
            ShowFreeProductName = _settings.ShowFreeProductName,
            FreeTextVariant = _settings.FreeTextVariant,
            ShippingRowSelector = _settings.RewriteShippingRow ? _settings.ShippingRowSelector : string.Empty,
            PlacementSelector = _settings.PlacementSelector,
            PlacementMode = _settings.PlacementMode,
            InkColor = _settings.InkColor
        };

        if (!_settings.IsEnabled)
            return Render(model, $"{widgetZone}; akce vypnuta v nastaveni");

        //v košíku obsluhujeme jen tu jednu zónu, kterou má admin vybranou
        var inCart = string.Equals(widgetZone, _settings.CartWidgetZone, StringComparison.OrdinalIgnoreCase);
        var onProduct = widgetZone == PublicWidgetZones.ProductDetailsBottom;

        if (inCart && !_settings.ShowWidgetInCart)
        {
            //2.2.0: i se schovaným boxem předáme stránce kusy zdarma pro odečet PV
            if (_settings.ExcludeFreeItemsFromPv)
            {
                var pvCustomer = await _workContext.GetCurrentCustomerAsync();
                var pvStore = await _storeContext.GetCurrentStoreAsync();
                var pvCart = await _shoppingCartService.GetShoppingCartAsync(pvCustomer, ShoppingCartType.ShoppingCart, pvStore.Id);
                model.PvFreeQuantities = (await _threePlusOneService.CalculateAsync(pvCart)).FreeProductQuantities;
            }
            return Render(model, $"{widgetZone}; box v kosiku vypnuty");
        }
        if (onProduct && !_settings.ShowWidgetOnProductPage)
            return Render(model, $"{widgetZone}; box na produktu vypnuty");

        if (onProduct)
        {
            //na detailu produktu jen informace, že produkt je v akci
            var productId = additionalData switch
            {
                Nop.Web.Models.Catalog.ProductDetailsModel p => p.Id,
                int id => id,
                _ => 0
            };

            model.Show = await _threePlusOneService.IsEligibleProductAsync(productId);

            //stav akce podle košíku: kolik kusů zbývá, případně co už je zdarma, a řádky se sloty
            if (model.Show)
            {
                var productCustomer = await _workContext.GetCurrentCustomerAsync();
                var productStore = await _storeContext.GetCurrentStoreAsync();
                var productCart = await _shoppingCartService.GetShoppingCartAsync(productCustomer, ShoppingCartType.ShoppingCart, productStore.Id);
                var productResult = await _threePlusOneService.CalculateAsync(productCart);

                if (productResult.HasEligibleItems)
                {
                    model.EligibleUnits = productResult.EligibleUnits;
                    model.FreeUnits = productResult.FreeUnits;
                    model.UnitsToNextFree = productResult.UnitsToNextFree;
                    model.HasDiscount = productResult.FreeUnits > 0;
                    model.FreeProductNames = productResult.FreeProductNames;
                    model.Pulse = _settings.PulseWhenEligible && productResult.UnitsToNextFree > 0;
                }

                //1.4.0: ikonky kusů stejně jako v košíku (s prázdným košíkem jedna prázdná řada)
                if (productResult.GroupSize <= 0)
                    productResult.GroupSize = model.BuyQuantity + model.FreeQuantity;
                model.Rows = BuildRows(productResult, model.FreeQuantity, out var productHiddenGroups);
                model.HiddenGroups = productHiddenGroups;
            }

            return Render(model, $"{widgetZone}; produkt={productId}; vAkci={model.Show}; kusu v akci={model.EligibleUnits}; zdarma={model.FreeUnits}");
        }

        if (!inCart)
            return Render(model, $"{widgetZone}; neobsluhovana zona");

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        var result = await _threePlusOneService.CalculateAsync(cart);
        if (!result.HasEligibleItems)
            return Render(model, $"{widgetZone}; radku v kosiku={cart.Count}; zadny kus ze zapojenych kategorii");

        var taxDisplayType = await _workContext.GetTaxDisplayTypeAsync();
        var amount = taxDisplayType == Nop.Core.Domain.Tax.TaxDisplayType.IncludingTax
            ? result.DiscountAmountInclTax
            : result.DiscountAmountExclTax;

        model.Show = true;
        model.EligibleUnits = result.EligibleUnits;
        model.FreeUnits = result.FreeUnits;
        model.UnitsToNextFree = result.UnitsToNextFree;
        model.HasDiscount = result.FreeUnits > 0;
        //2.6.0: částka v měně zákazníka (stejně jako řádek slevy v souhrnu košíku)
        var amountInCurrency = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(amount, await _workContext.GetWorkingCurrencyAsync());
        model.DiscountAmountValue = Math.Round(amountInCurrency, 2);
        model.DiscountAmount = await _priceFormatter.FormatPriceAsync(amountInCurrency);
        model.FreeProductNames = result.FreeProductNames;
        model.FreeCartItemQuantities = result.FreeCartItemQuantities;
        model.FromCart = true;
        if (_settings.ExcludeFreeItemsFromPv)
            model.PvFreeQuantities = result.FreeProductQuantities;
        model.CompletedGroups = result.GroupSize > 0 ? result.EligibleUnits / result.GroupSize : 0;
        model.CurrentGroupComplete = result.UnitsInCurrentGroup == result.GroupSize;
        //pulzujeme jen když má zákazník v košíku zboží z akce a ještě je co získat
        model.Pulse = _settings.PulseWhenEligible && result.EligibleUnits > 0 && result.UnitsToNextFree > 0;
        model.FreeShippingAchieved = await IsFreeShippingAchievedAsync(cart);
        model.Rows = BuildRows(result, model.FreeQuantity, out var hiddenGroups);
        model.HiddenGroups = hiddenGroups;

        return Render(model, $"{widgetZone}; kusu v akci={result.EligibleUnits}; zdarma={result.FreeUnits}; sleva={result.DiscountAmountExclTax}");
    }
}
