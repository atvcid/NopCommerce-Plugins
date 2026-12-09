using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Orders;
using Nop.Core.Infrastructure;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.Orders;

namespace Nop.Plugin.Misc.ThreePlusOne.Services;

/// <summary>
/// 2.10.0: logika akce 3+1 ve výpočtu objednávky. Volá ji odvozená třída, kterou plugin vytvoří
/// za běhu nad právě registrovaným výpočtem (jádro nopCommerce nebo jiný plugin, např. Hierix),
/// viz ThreePlusOneTypeBuilder. Oba pluginy se tak doplňují a nepřepisují.
/// </summary>
public static class ThreePlusOneHooks
{
    /// <summary>
    /// K slevě z mezisoučtu (kupony, jiné pluginy) přičte slevu za kusy zdarma z akce 3+1
    /// </summary>
    public static async Task<(decimal, List<Discount>)> SubtotalDiscountAsync(
        Task<(decimal, List<Discount>)> inner, Customer customer, decimal orderSubTotal)
    {
        var (discountAmount, appliedDiscounts) = await inner;

        var settings = EngineContext.Current.Resolve<ThreePlusOneSettings>();
        if (settings == null || !settings.IsEnabled || customer == null)
            return (discountAmount, appliedDiscounts);

        var result = await EngineContext.Current.Resolve<IThreePlusOneService>().CalculateForCustomerAsync(customer);
        if (result.DiscountAmountExclTax <= decimal.Zero)
            return (discountAmount, appliedDiscounts);

        discountAmount += result.DiscountAmountExclTax;

        //sleva nikdy nesmí přesáhnout mezisoučet
        if (discountAmount > orderSubTotal)
            discountAmount = orderSubTotal;

        return (discountAmount, appliedDiscounts);
    }

    /// <summary>
    /// 2.3.0: při platbě PV body (věrnostními body) musí zákazník vždy doplatit aspoň
    /// MinimumPaymentWithRewardPoints (2.4.0: v jiné měně podle MinimumPaymentByCurrency).
    /// Použité body případně sníží tak, aby k úhradě zbyla aspoň tato částka.
    /// </summary>
    public static async Task<(decimal?, decimal, List<Discount>, List<AppliedGiftCard>, int, decimal)> ShoppingCartTotalAsync(
        IOrderTotalCalculationService self,
        Task<(decimal?, decimal, List<Discount>, List<AppliedGiftCard>, int, decimal)> inner,
        IList<ShoppingCartItem> cart, bool? useRewardPoints, bool usePaymentMethodAdditionalFee)
    {
        var result = await inner;
        var (shoppingCartTotal, discountAmount, appliedDiscounts, appliedGiftCards, redeemedPoints, redeemedAmount) = result;

        //2.10.2: sleva z celé objednávky od jiného pluginu (Hierix počítá vlastní 3+1) se při platné akci 3+1 nepoužije,
        //2.10.3: jen když je stejně velká jako naše sleva 3+1.
        //2.11.1: slevy nopCommerce (kupon na celou objednávku má Id > 0) se nejdřív odečtou a zůstávají,
        //dřív kupon zablokoval celé porovnání a kus zdarma se pak odečetl dvakrát (Hierix + naše 3+1).
        var settings = EngineContext.Current.Resolve<ThreePlusOneSettings>();
        if (settings.IsEnabled && settings.IgnoreOtherOrderTotalDiscount && shoppingCartTotal.HasValue
            && discountAmount > decimal.Zero && cart?.Any() == true)
        {
            var nopSlevy = appliedDiscounts?.Where(d => d != null && d.Id > 0).ToList() ?? new List<Discount>();
            var castNop = decimal.Zero;
            if (nopSlevy.Any())
            {
                //základ před slevou z objednávky: body i dárkové poukazy se odečítají až po ní
                var zaklad = shoppingCartTotal.Value + discountAmount + redeemedAmount
                             + (appliedGiftCards?.Sum(g => g.AmountCanBeUsed) ?? decimal.Zero);
                var discountService = EngineContext.Current.Resolve<IDiscountService>();
                foreach (var d in nopSlevy)
                    castNop += discountService.GetDiscountAmount(d, zaklad);
                castNop = Math.Min(castNop, discountAmount);
            }
            var cizi = discountAmount - castNop;

            var akce = await EngineContext.Current.Resolve<IThreePlusOneService>().CalculateAsync(cart);
            //2.10.3: jen když se sleva rovná naší slevě 3+1 (s DPH nebo bez, tolerance 0,05), jiné slevy Hierixu zůstávají
            const decimal tolerance = 0.05m;
            var stejna = cizi > decimal.Zero
                         && (Math.Abs(cizi - akce.DiscountAmountInclTax) <= tolerance
                             || Math.Abs(cizi - akce.DiscountAmountExclTax) <= tolerance);
            if (akce.DiscountAmountExclTax > decimal.Zero && stejna)
            {
                shoppingCartTotal += cizi;
                discountAmount -= cizi;
                appliedDiscounts = nopSlevy;
                result = (shoppingCartTotal, discountAmount, appliedDiscounts, appliedGiftCards, redeemedPoints, redeemedAmount);
            }
        }

        if (!shoppingCartTotal.HasValue || redeemedPoints <= 0)
            return result;

        var minimum = await GetMinimumPaymentWithRewardPointsAsync();
        if (minimum <= decimal.Zero)
            return result;

        var total = shoppingCartTotal.Value;
        if (total >= minimum)
            return result;

        var rewardPointsSettings = EngineContext.Current.Resolve<RewardPointsSettings>();

        //částka před odečtem bodů a kolik z ní smí body pokrýt
        var beforePoints = total + redeemedAmount;
        var maxAmount = beforePoints - minimum;
        var points = 0;
        if (maxAmount > decimal.Zero && rewardPointsSettings.ExchangeRate > decimal.Zero)
            points = (int)Math.Floor(maxAmount / rewardPointsSettings.ExchangeRate);
        if (points > redeemedPoints)
            points = redeemedPoints;
        if (points > 0 && !self.CheckMinimumRewardPointsToUseRequirement(points))
            points = 0;

        var amount = points > 0 ? await self.ConvertRewardPointsToAmountAsync(points) : decimal.Zero;
        if (amount > maxAmount)
            amount = Math.Max(decimal.Zero, maxAmount);

        return (beforePoints - amount, discountAmount, appliedDiscounts, appliedGiftCards, points, amount);
    }

    private static async Task<decimal> GetMinimumPaymentWithRewardPointsAsync()
    {
        var settings = EngineContext.Current.Resolve<ThreePlusOneSettings>();
        var minimum = settings.MinimumPaymentWithRewardPoints;
        var perCurrency = MinimumPaymentByCurrency.Parse(settings.MinimumPaymentByCurrency);
        if (perCurrency.Count == 0)
            return minimum;

        var currency = await EngineContext.Current.Resolve<IWorkContext>().GetWorkingCurrencyAsync();
        if (currency != null && perCurrency.TryGetValue(currency.CurrencyCode, out var amount))
            return amount <= decimal.Zero
                ? decimal.Zero
                : await EngineContext.Current.Resolve<ICurrencyService>().ConvertToPrimaryStoreCurrencyAsync(amount, currency);

        return minimum;
    }
}
