using Fermatigo.ProductMarks.Models;
using Microsoft.AspNetCore.Mvc;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Fermatigo.ProductMarks.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class FmMarksController : BasePluginController
{
    private const string ViewPath = "~/Plugins/Fermatigo.ProductMarks/Views/Admin/Configure.cshtml";

    private readonly ISettingService _settingService;
    private readonly IPermissionService _permissionService;
    private readonly INotificationService _notificationService;
    private readonly ISpecificationAttributeService _specificationAttributeService;
    private readonly IPictureService _pictureService;

    public FmMarksController(
        ISettingService settingService,
        IPermissionService permissionService,
        INotificationService notificationService,
        ISpecificationAttributeService specificationAttributeService,
        IPictureService pictureService)
    {
        _settingService = settingService;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _specificationAttributeService = specificationAttributeService;
        _pictureService = pictureService;
    }

    private async Task<ConfigurationModel> PrepareModelAsync(ProductMarksSettings settings)
    {
        var model = new ConfigurationModel
        {
            NewBadgeFromMarkAsNew = settings.NewBadgeFromMarkAsNew,
            BadgesOnProductDetail = settings.BadgesOnProductDetail,
            PictogramAttributeId = settings.PictogramAttributeId,
            BadgeAttributeId = settings.BadgeAttributeId
        };

        var pictures = settings.GetPictures();
        var defaults = ProductMarksDefaults.DefaultPictograms
            .ToDictionary(p => ProductMarksDefaults.Slug(p.Name), p => p.Icon);

        if (settings.PictogramAttributeId > 0)
        {
            foreach (var option in await _specificationAttributeService.GetSpecificationAttributeOptionsBySpecificationAttributeAsync(settings.PictogramAttributeId))
            {
                var slug = ProductMarksDefaults.Slug(option.Name);
                var hasDefault = defaults.TryGetValue(slug, out var file);
                pictures.TryGetValue(option.Id, out var pictureId);
                var url = pictureId > 0 ? await _pictureService.GetPictureUrlAsync(pictureId, 120, showDefaultPicture: false) : string.Empty;
                if (string.IsNullOrEmpty(url))
                    url = ProductMarksDefaults.IconsPath + (hasDefault ? file : ProductMarksDefaults.FallbackIcon);
                model.Pictograms.Add(new PictogramRowModel
                {
                    OptionId = option.Id,
                    Name = option.Name,
                    PictureId = pictureId,
                    CurrentIconUrl = url,
                    HasDefaultIcon = hasDefault
                });
            }
        }

        if (settings.BadgeAttributeId > 0)
        {
            model.Badges = (await _specificationAttributeService.GetSpecificationAttributeOptionsBySpecificationAttributeAsync(settings.BadgeAttributeId))
                .Select(o => o.Name).ToList();
        }

        return model;
    }

    public async Task<IActionResult> Configure()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var settings = await _settingService.LoadSettingAsync<ProductMarksSettings>();
        return View(ViewPath, await PrepareModelAsync(settings));
    }

    [HttpPost, ActionName("Configure")]
    public async Task<IActionResult> ConfigurePost(ConfigurationModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var settings = await _settingService.LoadSettingAsync<ProductMarksSettings>();
        settings.NewBadgeFromMarkAsNew = model.NewBadgeFromMarkAsNew;
        settings.BadgesOnProductDetail = model.BadgesOnProductDetail;

        var pictures = settings.GetPictures();
        foreach (var row in model.Pictograms ?? new List<PictogramRowModel>())
        {
            if (row.PictureId > 0)
                pictures[row.OptionId] = row.PictureId;
            else
                pictures.Remove(row.OptionId);
        }
        settings.SetPictures(pictures);
        await _settingService.SaveSettingAsync(settings);

        _notificationService.SuccessNotification("Nastavení piktogramů a štítků je uložené.");
        return RedirectToAction("Configure");
    }
}
