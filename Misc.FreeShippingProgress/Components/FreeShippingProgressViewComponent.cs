using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Misc.FreeShippingProgress.Models;
using Nop.Plugin.Misc.FreeShippingProgress.Services;
using Nop.Services.Configuration;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Misc.FreeShippingProgress.Components;

public class FreeShippingProgressViewComponent : NopViewComponent
{
    private readonly IFreeShippingProgressService _service;
    private readonly ISettingService _settingService;
    private readonly IStoreContext _storeContext;

    public FreeShippingProgressViewComponent(
        IFreeShippingProgressService service,
        ISettingService settingService,
        IStoreContext storeContext)
    {
        _service = service;
        _settingService = settingService;
        _storeContext = storeContext;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var storeId  = (await _storeContext.GetCurrentStoreAsync()).Id; //2.1.1: obchod návštěvníka, ne výběr v administraci
        var settings = await _settingService.LoadSettingAsync<FreeShippingProgressSettings>(storeId);

        // Globální vypnutí pluginu
        if (!settings.IsEnabled)
            return Content(string.Empty);

        // PublicWidgetZones jsou properties (ne const) — switch expression nelze
        bool show = true;
        if (widgetZone == PublicWidgetZones.OrderSummaryContentBefore)
            show = settings.ShowInCart;
        else if (widgetZone == PublicWidgetZones.HeaderLinksAfter)
            show = settings.ShowInFlyoutCart;
        else if (widgetZone == PublicWidgetZones.ProductDetailsBottom)
            show = settings.ShowOnProductPage;

        if (!show)
            return Content(string.Empty);

        var status = await _service.GetStatusAsync();

        var model = new FreeShippingProgressModel
        {
            CartTotal       = status.CartTotal,
            Threshold       = status.Threshold,
            Remaining       = status.Remaining,
            PercentComplete = status.PercentComplete,
            IsAchieved      = status.IsAchieved,
            CurrencySymbol  = status.CurrencySymbol,
            CountryCode     = status.CountryCode,
            ProgressColor   = settings.ProgressColor,
            SuccessColor    = settings.SuccessColor,
            AnimateOnLoad   = settings.AnimateOnLoad,
        };

        return View(
            "~/Plugins/Misc.FreeShippingProgress/Views/FreeShippingProgress/Default.cshtml",
            model);
    }
}
