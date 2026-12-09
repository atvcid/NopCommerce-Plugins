using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Misc.ThreePlusOne.Services;

public partial interface IThreePlusOneService
{
    /// <summary>
    /// Spočítá akci 3+1 nad daným košíkem
    /// </summary>
    Task<ThreePlusOneResult> CalculateAsync(IList<ShoppingCartItem> cart);

    /// <summary>
    /// Spočítá akci 3+1 nad aktuálním košíkem zákazníka (pro výpočet slevy v objednávce)
    /// </summary>
    Task<ThreePlusOneResult> CalculateForCustomerAsync(Nop.Core.Domain.Customers.Customer customer);

    /// <summary>
    /// Patří produkt do některé ze zapojených kategorií?
    /// </summary>
    Task<bool> IsEligibleProductAsync(int productId);
}
