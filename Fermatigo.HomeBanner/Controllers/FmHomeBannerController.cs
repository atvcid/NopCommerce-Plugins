using Fermatigo.HomeBanner.Domain;
using Fermatigo.HomeBanner.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Fermatigo.HomeBanner.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class FmHomeBannerController : BasePluginController
{
    private const string ViewPath = HomeBannerDefaults.ViewRoot + "Admin/Configure.cshtml";

    private readonly ISettingService _settingService;
    private readonly IPermissionService _permissionService;
    private readonly INotificationService _notificationService;
    private readonly IPictureService _pictureService;
    private readonly ILanguageService _languageService;
    private readonly ILocalizationService _localizationService;

    public FmHomeBannerController(
        ISettingService settingService,
        IPermissionService permissionService,
        INotificationService notificationService,
        IPictureService pictureService,
        ILanguageService languageService,
        ILocalizationService localizationService)
    {
        _settingService = settingService;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _pictureService = pictureService;
        _languageService = languageService;
        _localizationService = localizationService;
    }

    #region Utilities

    private Task<bool> AuthorizedAsync()
        => _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_WIDGETS);

    private static List<BannerSlide> ReadSlides(HomeBannerSettings settings)
        => string.IsNullOrEmpty(settings.Slides)
            ? new List<BannerSlide>()
            : (JsonConvert.DeserializeObject<List<BannerSlide>>(settings.Slides) ?? new List<BannerSlide>())
                .OrderBy(s => s.DisplayOrder).ThenBy(s => s.Id).ToList();

    private async Task SaveSlidesAsync(HomeBannerSettings settings, List<BannerSlide> slides)
    {
        // pořadí vždy 0, 1, 2… podle seznamu
        for (var i = 0; i < slides.Count; i++)
            slides[i].DisplayOrder = i;
        settings.Slides = JsonConvert.SerializeObject(slides);
        await _settingService.SaveSettingAsync(settings, s => s.Slides, clearCache: true);
    }

    private async Task DeletePictureAsync(int pictureId)
    {
        if (pictureId > 0 && await _pictureService.GetPictureByIdAsync(pictureId) is { } picture)
            await _pictureService.DeletePictureAsync(picture);
    }

    /// <summary>Odkaz jen relativní (/…) nebo http(s), nic jiného (javascript: apod.).</summary>
    private static string CleanUrl(string? url)
    {
        var u = url?.Trim() ?? string.Empty;
        if (u.Length == 0)
            return u;
        if (u.StartsWith('/') && !u.StartsWith("//"))
            return u;
        return Uri.TryCreate(u, UriKind.Absolute, out var abs) && (abs.Scheme == Uri.UriSchemeHttp || abs.Scheme == Uri.UriSchemeHttps)
            ? u
            : string.Empty;
    }

    private async Task<string> ThumbAsync(int pictureId, int size)
    {
        if (pictureId <= 0 || await _pictureService.GetPictureByIdAsync(pictureId) is not { } picture)
            return string.Empty;
        return (await _pictureService.GetPictureUrlAsync(picture, size)).Url;
    }

    private async Task PrepareModelAsync(ConfigurationModel model, HomeBannerSettings settings)
    {
        var languages = await _languageService.GetAllLanguagesAsync(showHidden: true);
        model.AvailableZones = HomeBannerDefaults.Zones.Select(z => new SelectListItem(z.Value, z.Key)).ToList();
        model.AvailableDevices = HomeBannerDefaults.Devices.Select(d => new SelectListItem(d.Value, d.Key.ToString())).ToList();
        model.AvailableLanguages = new List<SelectListItem> { new("Všechny jazyky", "0") };
        foreach (var l in languages)
            model.AvailableLanguages.Add(new SelectListItem(l.Name, l.Id.ToString()));

        model.Slides.Clear();
        foreach (var s in ReadSlides(settings))
        {
            model.Slides.Add(new SlideRowModel
            {
                Id = s.Id,
                PictureUrl = await ThumbAsync(s.PictureId, 320),
                MobilePictureUrl = await ThumbAsync(s.MobilePictureId, 120),
                Title = s.Title,
                AltText = s.AltText,
                LinkUrl = s.LinkUrl,
                DeviceText = HomeBannerDefaults.Devices.TryGetValue(s.Device, out var d) ? d : HomeBannerDefaults.Devices[0],
                LanguageText = s.LanguageId == 0 ? "Všechny jazyky" : languages.FirstOrDefault(l => l.Id == s.LanguageId)?.Name ?? "?",
                Published = s.Published
            });
        }
    }

    #endregion

    #region Methods

    public async Task<IActionResult> Configure(int? edit = null)
    {
        if (!await AuthorizedAsync())
            return AccessDeniedView();

        var settings = await _settingService.LoadSettingAsync<HomeBannerSettings>();
        var model = new ConfigurationModel
        {
            Enabled = settings.Enabled,
            IntervalMs = settings.IntervalMs,
            TransitionMs = settings.TransitionMs,
            AccentColor = settings.AccentColor,
            MobileBreakpoint = settings.MobileBreakpoint,
            PauseOnHover = settings.PauseOnHover,
            ShowLabels = settings.ShowLabels,
            WidgetZone = settings.WidgetZone
        };

        if (edit > 0 && ReadSlides(settings).FirstOrDefault(s => s.Id == edit) is { } slide)
        {
            model.SlideId = slide.Id;
            model.PictureId = slide.PictureId;
            model.MobilePictureId = slide.MobilePictureId;
            model.Title = slide.Title;
            model.AltText = slide.AltText;
            model.LinkUrl = slide.LinkUrl;
            model.OpenInNewWindow = slide.OpenInNewWindow;
            model.Device = slide.Device;
            model.LanguageId = slide.LanguageId;
            model.Published = slide.Published;
        }

        await PrepareModelAsync(model, settings);
        return View(ViewPath, model);
    }

    [HttpPost, ActionName("Configure")]
    public async Task<IActionResult> ConfigurePost(ConfigurationModel model)
    {
        if (!await AuthorizedAsync())
            return AccessDeniedView();

        var settings = await _settingService.LoadSettingAsync<HomeBannerSettings>();
        settings.Enabled = model.Enabled;
        settings.IntervalMs = Math.Clamp(model.IntervalMs, 1000, 60000);
        settings.TransitionMs = Math.Clamp(model.TransitionMs, 0, 5000);
        settings.AccentColor = HomeBannerColor.Sanitize(model.AccentColor);
        settings.MobileBreakpoint = Math.Clamp(model.MobileBreakpoint, 320, 1200);
        settings.PauseOnHover = model.PauseOnHover;
        settings.ShowLabels = model.ShowLabels;
        settings.WidgetZone = HomeBannerDefaults.Zones.ContainsKey(model.WidgetZone ?? string.Empty)
            ? model.WidgetZone! : HomeBannerDefaults.WidgetZone;
        await _settingService.SaveSettingAsync(settings);

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
        return RedirectToAction(nameof(Configure));
    }

    [HttpPost]
    public async Task<IActionResult> SlideSave(ConfigurationModel model)
    {
        if (!await AuthorizedAsync())
            return AccessDeniedView();

        if (model.PictureId <= 0 && model.MobilePictureId <= 0)
        {
            _notificationService.ErrorNotification("Nahrajte obrázek pro počítač, nebo aspoň obrázek pro mobil.");
            return RedirectToAction(nameof(Configure), model.SlideId > 0 ? new { edit = model.SlideId } : null);
        }

        var settings = await _settingService.LoadSettingAsync<HomeBannerSettings>();
        var slides = ReadSlides(settings);
        var slide = model.SlideId > 0 ? slides.FirstOrDefault(s => s.Id == model.SlideId) : null;
        if (model.SlideId > 0 && slide == null)
        {
            _notificationService.ErrorNotification("Banner nebyl nalezen.");
            return RedirectToAction(nameof(Configure));
        }

        if (slide == null)
        {
            slide = new BannerSlide { Id = slides.Count == 0 ? 1 : slides.Max(s => s.Id) + 1 };
            slides.Add(slide);
        }
        else
        {
            // nahrazené nebo odebrané obrázky smazat
            if (slide.PictureId != model.PictureId)
                await DeletePictureAsync(slide.PictureId);
            if (slide.MobilePictureId != model.MobilePictureId)
                await DeletePictureAsync(slide.MobilePictureId);
        }

        var device = HomeBannerDefaults.Devices.ContainsKey(model.Device) ? model.Device : 0;
        // jen obrázek pro mobil = banner jen pro mobil
        if (model.PictureId <= 0)
            device = 2;

        slide.PictureId = Math.Max(model.PictureId, 0);
        slide.MobilePictureId = Math.Max(model.MobilePictureId, 0);
        slide.Title = model.Title?.Trim();
        slide.AltText = model.AltText?.Trim();
        slide.LinkUrl = CleanUrl(model.LinkUrl);
        slide.OpenInNewWindow = model.OpenInNewWindow;
        slide.Device = device;
        slide.LanguageId = Math.Max(model.LanguageId, 0);
        slide.Published = model.Published;

        await SaveSlidesAsync(settings, slides);

        if (!string.IsNullOrWhiteSpace(model.LinkUrl) && string.IsNullOrEmpty(slide.LinkUrl))
            _notificationService.WarningNotification("Odkaz musí začínat http://, https:// nebo /. Banner se uložil bez odkazu.");
        _notificationService.SuccessNotification(model.SlideId > 0 ? "Banner je uložený." : "Banner je přidaný.");
        return RedirectToAction(nameof(Configure));
    }

    [HttpPost]
    public async Task<IActionResult> SlideDelete(int id)
    {
        if (!await AuthorizedAsync())
            return AccessDeniedView();

        var settings = await _settingService.LoadSettingAsync<HomeBannerSettings>();
        var slides = ReadSlides(settings);
        if (slides.FirstOrDefault(s => s.Id == id) is { } slide)
        {
            slides.Remove(slide);
            await DeletePictureAsync(slide.PictureId);
            await DeletePictureAsync(slide.MobilePictureId);
            await SaveSlidesAsync(settings, slides);
            _notificationService.SuccessNotification("Banner je smazaný.");
        }

        return RedirectToAction(nameof(Configure));
    }

    [HttpPost]
    public async Task<IActionResult> SlideMove(int id, int direction)
    {
        if (!await AuthorizedAsync())
            return AccessDeniedView();

        var settings = await _settingService.LoadSettingAsync<HomeBannerSettings>();
        var slides = ReadSlides(settings);
        var index = slides.FindIndex(s => s.Id == id);
        var target = index + (direction < 0 ? -1 : 1);
        if (index >= 0 && target >= 0 && target < slides.Count)
        {
            (slides[index], slides[target]) = (slides[target], slides[index]);
            await SaveSlidesAsync(settings, slides);
        }

        return RedirectToAction(nameof(Configure));
    }

    [HttpPost]
    public async Task<IActionResult> SlideToggle(int id)
    {
        if (!await AuthorizedAsync())
            return AccessDeniedView();

        var settings = await _settingService.LoadSettingAsync<HomeBannerSettings>();
        var slides = ReadSlides(settings);
        if (slides.FirstOrDefault(s => s.Id == id) is { } slide)
        {
            slide.Published = !slide.Published;
            await SaveSlidesAsync(settings, slides);
        }

        return RedirectToAction(nameof(Configure));
    }

    #endregion
}
