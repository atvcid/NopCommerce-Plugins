using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Tax;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Shipping;
using Nop.Services.Tax;

namespace Nop.Plugin.Misc.ThreePlusOne.Services;

/// <summary>
/// Rozšíření jádrového výpočtu objednávky o slevu za akci 3+1.
///
/// Napojujeme se do GetOrderSubtotalDiscountAsync – jediného místa, kterým prochází
/// jak výpočet košíku a checkoutu, tak přepočet objednávky v administraci.
/// Sleva se tak automaticky promítne do mezisoučtu, DPH (poměrově dle sazeb),
/// dopravy zdarma nad X i do uložené objednávky (OrderSubTotalDiscount).
/// </summary>
public class ThreePlusOneOrderTotalCalculationService : OrderTotalCalculationService
{
    protected readonly IThreePlusOneService _threePlusOneService;
    protected readonly ThreePlusOneSettings _threePlusOneSettings;
    protected readonly RewardPointsSettings _fwRewardPointsSettings;
    protected readonly ICurrencyService _fwCurrencyService;

    public ThreePlusOneOrderTotalCalculationService(CatalogSettings catalogSettings,
        IAddressService addressService,
        IAttributeParser<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeParser,
        ICustomerService customerService,
        IDiscountService discountService,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        IOrderService orderService,
        IPaymentService paymentService,
        IPriceCalculationService priceCalculationService,
        IProductService productService,
        IRewardPointService rewardPointService,
        IShippingPluginManager shippingPluginManager,
        IShippingService shippingService,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        ITaxService taxService,
        IWorkContext workContext,
        RewardPointsSettings rewardPointsSettings,
        ShippingSettings shippingSettings,
        ShoppingCartSettings shoppingCartSettings,
        TaxSettings taxSettings,
        IThreePlusOneService threePlusOneService,
        ThreePlusOneSettings threePlusOneSettings,
        ICurrencyService currencyService)
        : base(catalogSettings,
            addressService,
            checkoutAttributeParser,
            customerService,
            discountService,
            genericAttributeService,
            giftCardService,
            orderService,
            paymentService,
            priceCalculationService,
            productService,
            rewardPointService,
            shippingPluginManager,
            shippingService,
            shoppingCartService,
            storeContext,
            taxService,
            workContext,
            rewardPointsSettings,
            shippingSettings,
            shoppingCartSettings,
            taxSettings)
    {
        _threePlusOneService = threePlusOneService;
        _threePlusOneSettings = threePlusOneSettings;
        _fwRewardPointsSettings = rewardPointsSettings;
        _fwCurrencyService = currencyService;
    }

    /// <summary>
    /// 2.3.0: při platbě PV body (věrnostními body) musí zákazník vždy doplatit aspoň
    /// ThreePlusOneSettings.MinimumPaymentWithRewardPoints (výchozí 100 Kč) jinou platební metodou,
    /// 2.4.0: v jiné měně podle MinimumPaymentByCurrency.
    /// Jádro nejdřív spočítá použité body samo, tady je případně snížíme tak, aby k úhradě
    /// zbyla aspoň tato částka. Výpočet projde košíkem, pokladnou i uložením objednávky
    /// (OrderProcessingService bere redeemedRewardPoints odsud), takže se odečte jen tolik bodů.
    /// </summary>
    public override async Task<(decimal? shoppingCartTotal, decimal discountAmount, List<Discount> appliedDiscounts, List<AppliedGiftCard> appliedGiftCards, int redeemedRewardPoints, decimal redeemedRewardPointsAmount)> GetShoppingCartTotalAsync(
        IList<ShoppingCartItem> cart, bool? useRewardPoints = null, bool usePaymentMethodAdditionalFee = true)
    {
        var result = await base.GetShoppingCartTotalAsync(cart, useRewardPoints, usePaymentMethodAdditionalFee);

        if (!result.shoppingCartTotal.HasValue || result.redeemedRewardPoints <= 0)
            return result;

        var minimum = await GetMinimumPaymentWithRewardPointsAsync();
        if (minimum <= decimal.Zero)
            return result;

        var total = result.shoppingCartTotal.Value;
        if (total >= minimum)
            return result;

        //částka před odečtem bodů a kolik z ní smí body pokrýt
        var beforePoints = total + result.redeemedRewardPointsAmount;
        var maxAmount = beforePoints - minimum;
        var points = 0;
        if (maxAmount > decimal.Zero && _fwRewardPointsSettings.ExchangeRate > decimal.Zero)
            points = (int)Math.Floor(maxAmount / _fwRewardPointsSettings.ExchangeRate);
        if (points > result.redeemedRewardPoints)
            points = result.redeemedRewardPoints;
        if (points > 0 && !CheckMinimumRewardPointsToUseRequirement(points))
            points = 0;

        var amount = points > 0 ? await ConvertRewardPointsToAmountAsync(points) : decimal.Zero;
        if (amount > maxAmount)
            amount = Math.Max(decimal.Zero, maxAmount);

        return (beforePoints - amount, result.discountAmount, result.appliedDiscounts, result.appliedGiftCards, points, amount);
    }

    /// <summary>
    /// 2.4.0: minimální doplatek v hlavní měně obchodu. Když má měna zákazníka vlastní hodnotu
    /// (MinimumPaymentByCurrency), přepočte se z ní, jinak platí MinimumPaymentWithRewardPoints.
    /// </summary>
    protected virtual async Task<decimal> GetMinimumPaymentWithRewardPointsAsync()
    {
        var minimum = _threePlusOneSettings.MinimumPaymentWithRewardPoints;
        var perCurrency = MinimumPaymentByCurrency.Parse(_threePlusOneSettings.MinimumPaymentByCurrency);
        if (perCurrency.Count == 0)
            return minimum;

        var currency = await _workContext.GetWorkingCurrencyAsync();
        if (currency != null && perCurrency.TryGetValue(currency.CurrencyCode, out var amount))
            return amount <= decimal.Zero ? decimal.Zero : await _fwCurrencyService.ConvertToPrimaryStoreCurrencyAsync(amount, currency);

        return minimum;
    }

    /// <summary>
    /// K standardní slevě z mezisoučtu přičte slevu za kusy zdarma z akce 3+1
    /// </summary>
    protected override async Task<(decimal orderDiscount, List<Discount> appliedDiscounts)> GetOrderSubtotalDiscountAsync(
        Customer customer, decimal orderSubTotal)
    {
        var (discountAmount, appliedDiscounts) = await base.GetOrderSubtotalDiscountAsync(customer, orderSubTotal);

        if (!_threePlusOneSettings.IsEnabled || customer == null)
            return (discountAmount, appliedDiscounts);

        var result = await _threePlusOneService.CalculateForCustomerAsync(customer);
        if (result.DiscountAmountExclTax <= decimal.Zero)
            return (discountAmount, appliedDiscounts);

        discountAmount += result.DiscountAmountExclTax;

        //sleva nikdy nesmí přesáhnout mezisoučet
        if (discountAmount > orderSubTotal)
            discountAmount = orderSubTotal;

        return (discountAmount, appliedDiscounts);
    }
}
