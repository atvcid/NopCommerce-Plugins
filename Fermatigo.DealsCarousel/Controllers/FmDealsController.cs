using Fermatigo.DealsCarousel.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Fermatigo.DealsCarousel.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class FmDealsController : BasePluginController
{
    private const string ViewPath = "~/Plugins/Fermatigo.DealsCarousel/Views/Admin/Configure.cshtml";

    private readonly ISettingService _settingService;
    private readonly IPermissionService _permissionService;
    private readonly INotificationService _notificationService;
    private readonly ICategoryService _categoryService;

    public FmDealsController(
        ISettingService settingService,
        IPermissionService permissionService,
        INotificationService notificationService,
        ICategoryService categoryService)
    {
        _settingService = settingService;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _categoryService = categoryService;
    }

    private async Task FillListsAsync(ConfigurationModel model)
    {
        var categories = await _categoryService.GetAllCategoriesAsync(showHidden: true);
        model.AvailableCategories = new List<SelectListItem> { new("Vyberte kategorii", "0") };
        foreach (var category in categories)
            model.AvailableCategories.Add(new SelectListItem(await _categoryService.GetFormattedBreadCrumbAsync(category, categories), category.Id.ToString()));

        model.AvailableLayouts = DealsCarouselDefaults.Layouts.Select(l => new SelectListItem(l.Value, l.Key)).ToList();
        model.AvailableZones = DealsCarouselDefaults.Zones.Select(z => new SelectListItem(z.Value, z.Key)).ToList();
    }

    public async Task<IActionResult> Configure()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var settings = await _settingService.LoadSettingAsync<DealsCarouselSettings>();
        var model = new ConfigurationModel
        {
            Enabled = settings.Enabled,
            Title = settings.Title,
            CategoryId = settings.CategoryId,
            MaxProducts = settings.MaxProducts,
            WidgetZone = settings.WidgetZone,
            Layout = settings.Layout,
            ShowPv = settings.ShowPv
        };
        await FillListsAsync(model);
        return View(ViewPath, model);
    }

    [HttpPost, ActionName("Configure")]
    public async Task<IActionResult> ConfigurePost(ConfigurationModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var settings = await _settingService.LoadSettingAsync<DealsCarouselSettings>();
        settings.Enabled = model.Enabled;
        settings.Title = string.IsNullOrWhiteSpace(model.Title) ? DealsCarouselDefaults.Title : model.Title.Trim();
        settings.CategoryId = model.CategoryId;
        settings.MaxProducts = Math.Clamp(model.MaxProducts, 1, 48);
        settings.WidgetZone = DealsCarouselDefaults.Zones.ContainsKey(model.WidgetZone ?? string.Empty)
            ? model.WidgetZone!
            : DealsCarouselDefaults.WidgetZone;
        settings.Layout = DealsCarouselDefaults.Layouts.ContainsKey(model.Layout ?? string.Empty)
            ? model.Layout!
            : DealsCarouselDefaults.LayoutBento;
        settings.ShowPv = model.ShowPv;
        await _settingService.SaveSettingAsync(settings);

        _notificationService.SuccessNotification("Nastavení bloku je uložené.");
        return RedirectToAction("Configure");
    }
}
