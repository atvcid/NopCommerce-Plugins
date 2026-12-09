using Fermatigo.FreeGift.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Services.Localization;
using Nop.Services.Logging;

namespace Fermatigo.FreeGift.Infrastructure;

/// <summary>
/// Dárkový produkt nejde vložit do košíku tlačítkem Koupit (ze seznamu produktů ani z detailu).
/// Dřív se vložil a synchronizace dárku ho hned zase odebrala, takže zákazník viděl „přidáno do
/// košíku“ a pak produkt zmizel. Teď dostane rovnou hlášku, že dárek se přidá sám, jakmile na něj
/// získá nárok. Plugin dárek vkládá přímo (mimo tyto akce), takže ho blokace neovlivní.
/// Seznam přání a ostatní cesty do košíku dál hlídá synchronizace dárku.
/// </summary>
public class GiftAddToCartFilter : IAsyncActionFilter
{
    private readonly FreeGiftService _service;
    private readonly FermatigoFreeGiftSettings _settings;
    private readonly ILocalizationService _localizationService;
    private readonly IWorkContext _workContext;
    private readonly ILogger _logger;

    public GiftAddToCartFilter(FreeGiftService service, FermatigoFreeGiftSettings settings,
        ILocalizationService localizationService, IWorkContext workContext, ILogger logger)
    {
        _workContext = workContext;
        _service = service;
        _settings = settings;
        _localizationService = localizationService;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        try
        {
            if (_settings.Enabled
                && context.ActionDescriptor is ControllerActionDescriptor action
                && IsAddToCart(action)
                && IsShoppingCart(context)
                && TryGetInt(context, "productId", out var productId)
                && _service.GetAllGiftProductIds().Contains(productId))
            {
                // Text z Textových zdrojů; dokud ho tam aktualizace pluginu nezapíše, výchozí překlad.
                var language = await _workContext.GetWorkingLanguageAsync();
                var code = FreeGiftService.TwoLetterCode(language?.LanguageCulture, language?.UniqueSeoCode);
                var fallback = GiftTranslations.For(code).GetValueOrDefault(FreeGiftService.TextKeys.NotForSale, string.Empty);
                var message = await _localizationService.GetResourceAsync(FreeGiftService.TextKeys.NotForSale,
                    language?.Id ?? 0, logIfNotFound: false, defaultValue: fallback, returnEmptyIfNotFound: false);
                if (string.IsNullOrWhiteSpace(message) || message.Equals(FreeGiftService.TextKeys.NotForSale, StringComparison.OrdinalIgnoreCase))
                    message = fallback;
                context.Result = new JsonResult(new { success = false, message });
                return;
            }
        }
        catch (Exception ex)
        {
            // Chyba kontroly nesmí zablokovat nákup; dárek pak odebere synchronizace košíku.
            await _logger.WarningAsync("Fermatigo.FreeGift: kontrola přidání dárku do košíku selhala.", ex);
        }

        await next();
    }

    private static bool IsAddToCart(ControllerActionDescriptor action)
    {
        if (action.RouteValues.TryGetValue("area", out var area) && !string.IsNullOrEmpty(area))
            return false;
        if (!string.Equals(action.ControllerName, "ShoppingCart", StringComparison.OrdinalIgnoreCase))
            return false;
        return string.Equals(action.ActionName, "AddProductToCart_Catalog", StringComparison.OrdinalIgnoreCase)
            || string.Equals(action.ActionName, "AddProductToCart_Details", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Jen košík; do seznamu přání si dárek uložit smí.</summary>
    private static bool IsShoppingCart(ActionExecutingContext context)
        => !TryGetInt(context, "shoppingCartTypeId", out var typeId) || typeId == (int)ShoppingCartType.ShoppingCart;

    private static bool TryGetInt(ActionExecutingContext context, string name, out int value)
    {
        value = 0;
        if (context.ActionArguments.TryGetValue(name, out var arg) && arg != null)
        {
            if (arg is int i) { value = i; return true; }
            return int.TryParse(arg.ToString(), out value);
        }
        if (context.RouteData.Values.TryGetValue(name, out var route) && route != null)
            return int.TryParse(route.ToString(), out value);
        return false;
    }
}
