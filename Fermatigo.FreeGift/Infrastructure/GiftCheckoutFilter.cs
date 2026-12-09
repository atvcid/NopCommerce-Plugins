using Fermatigo.FreeGift.Services;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Nop.Services.Logging;

namespace Fermatigo.FreeGift.Infrastructure;

/// <summary>
/// Před každým krokem pokladny a před zobrazením košíku srovná dárek podle skutečného nároku.
/// Je to poslední pojistka před odesláním objednávky: zákazník bez nároku dárek v objednávce
/// mít nebude, zákazník s nárokem ho tam bude mít jako běžnou položku.
/// </summary>
public class GiftCheckoutFilter : IAsyncActionFilter
{
    private readonly FreeGiftService _service;
    private readonly FermatigoFreeGiftSettings _settings;
    private readonly ILogger _logger;

    public GiftCheckoutFilter(FreeGiftService service, FermatigoFreeGiftSettings settings, ILogger logger)
    {
        _service = service;
        _settings = settings;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (_settings.Enabled && _settings.AutoAddToCart
            && context.ActionDescriptor is ControllerActionDescriptor action
            && IsGuarded(action))
        {
            try
            {
                await _service.SyncCartAsync();
            }
            catch (Exception ex)
            {
                await _logger.WarningAsync("Fermatigo.FreeGift: kontrola dárku před pokladnou selhala.", ex);
            }
        }

        await next();
    }

    private static bool IsGuarded(ControllerActionDescriptor action)
    {
        // Jen veřejná část obchodu (administrace má oblast "Admin").
        if (action.RouteValues.TryGetValue("area", out var area) && !string.IsNullOrEmpty(area))
            return false;

        if (string.Equals(action.ControllerName, "Checkout", StringComparison.OrdinalIgnoreCase))
            return true;

        return string.Equals(action.ControllerName, "ShoppingCart", StringComparison.OrdinalIgnoreCase)
            && string.Equals(action.ActionName, "Cart", StringComparison.OrdinalIgnoreCase);
    }
}
