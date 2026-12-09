using Fermatigo.HomeBanner.Domain;
using Fermatigo.HomeBanner.Models;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Services.Configuration;
using Nop.Services.Media;
using Nop.Web.Framework.Components;

namespace Fermatigo.HomeBanner.Components;

public class HomeBannerViewComponent : NopViewComponent
{
    private readonly ISettingService _settingService;
    private readonly IPictureService _pictureService;
    private readonly IStaticCacheManager _staticCacheManager;
    private readonly IWebHelper _webHelper;
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;

    public HomeBannerViewComponent(
        ISettingService settingService,
        IPictureService pictureService,
        IStaticCacheManager staticCacheManager,
        IWebHelper webHelper,
        IWorkContext workContext,
        IStoreContext storeContext)
    {
        _settingService = settingService;
        _pictureService = pictureService;
        _staticCacheManager = staticCacheManager;
        _webHelper = webHelper;
        _workContext = workContext;
        _storeContext = storeContext;
    }

    private async Task<string> GetPictureUrlAsync(int pictureId)
    {
        if (pictureId <= 0)
            return string.Empty;

        var key = _staticCacheManager.PrepareKeyForDefaultCache(HomeBannerDefaults.PictureUrlKey,
            pictureId, _webHelper.IsCurrentConnectionSecured());

        // původní velikost, bez zmenšení (WebP zůstane WebP)
        return await _staticCacheManager.GetAsync(key, async () =>
            await _pictureService.GetPictureUrlAsync(pictureId, showDefaultPicture: false) ?? string.Empty);
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var settings = await _settingService.LoadSettingAsync<HomeBannerSettings>(store.Id);
        if (!settings.Enabled || string.IsNullOrEmpty(settings.Slides))
            return Content(string.Empty);

        var language = await _workContext.GetWorkingLanguageAsync();
        var slides = (JsonConvert.DeserializeObject<List<BannerSlide>>(settings.Slides) ?? new List<BannerSlide>())
            .Where(s => s.Published && (s.LanguageId == 0 || s.LanguageId == language.Id))
            .OrderBy(s => s.DisplayOrder).ThenBy(s => s.Id);

        var model = new PublicInfoModel
        {
            IntervalMs = Math.Clamp(settings.IntervalMs, 1000, 60000),
            TransitionMs = Math.Clamp(settings.TransitionMs, 0, 5000),
            AccentColor = HomeBannerColor.Sanitize(settings.AccentColor),
            MobileBreakpoint = Math.Clamp(settings.MobileBreakpoint, 320, 1200),
            PauseOnHover = settings.PauseOnHover,
            ShowLabels = settings.ShowLabels
        };

        foreach (var slide in slides)
        {
            var main = await GetPictureUrlAsync(slide.PictureId);
            var mobile = await GetPictureUrlAsync(slide.MobilePictureId);
            if (string.IsNullOrEmpty(main))
            {
                // banner jen s obrázkem pro mobil se zobrazí jen na mobilu
                if (string.IsNullOrEmpty(mobile))
                    continue;
                main = mobile;
                mobile = string.Empty;
                slide.Device = 2;
            }

            model.Slides.Add(new PublicSlideModel
            {
                PictureUrl = main,
                MobilePictureUrl = mobile,
                Title = slide.Title,
                AltText = slide.AltText,
                LinkUrl = slide.LinkUrl,
                OpenInNewWindow = slide.OpenInNewWindow,
                Device = slide.Device == 1 ? "desktop" : slide.Device == 2 ? "mobile" : "all"
            });
        }

        if (!model.Slides.Any())
            return Content(string.Empty);

        if (model.Slides.FirstOrDefault(s => s.Device != "mobile") is { } firstDesktop)
            firstDesktop.FirstDesktop = true;
        if (model.Slides.FirstOrDefault(s => s.Device != "desktop") is { } firstMobile)
            firstMobile.FirstMobile = true;

        return View(HomeBannerDefaults.ViewRoot + "PublicInfo.cshtml", model);
    }
}
