using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Nop.Core;
using Nop.Plugin.Widgets.Swiper.Domain;
using Nop.Plugin.Widgets.Swiper.Models;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Widgets.Swiper.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class WidgetSwiperController : BasePluginController
{
    #region Fields

    protected readonly ILocalizationService _localizationService;
    protected readonly INotificationService _notificationService;
    protected readonly IPictureService _pictureService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;

    #endregion

    #region Ctor

    public WidgetSwiperController(ILocalizationService localizationService,
        INotificationService notificationService,
        IPictureService pictureService,
        ISettingService settingService,
        IStoreContext storeContext)
    {
        _localizationService = localizationService;
        _notificationService = notificationService;
        _pictureService = pictureService;
        _settingService = settingService;
        _storeContext = storeContext;
    }

    #endregion

    #region Utilities

    protected virtual async Task<List<Slide>> GetSlidesForStoreAsync(int storeId)
    {
        var key = $"{nameof(SwiperSettings)}.{nameof(SwiperSettings.Slides)}";

        //load settings for a chosen store scope
        var slidesSetting = await _settingService.GetSettingByKeyAsync(key, string.Empty, storeId: storeId, loadSharedValueIfNotFound: false);

        if (string.IsNullOrEmpty(slidesSetting))
            return new List<Slide>();

        return JsonConvert.DeserializeObject<List<Slide>>(slidesSetting);
    }

    #endregion

    #region Methods

    /// <summary>Fermatigo: popis volby „Zobrazit na“</summary>
    public static string DeviceText(int device) => device switch
    {
        1 => "Jen počítač a tablet",
        2 => "Jen mobil",
        _ => "Všude"
    };

    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure(int? mobileSlide = null)
    {
        //load settings for a chosen store scope
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var sliderSettings = await _settingService.LoadSettingAsync<SwiperSettings>(storeScope);

        var model = new ConfigurationModel
        {
            ShowNavigation = sliderSettings.ShowNavigation,
            ShowPagination = sliderSettings.ShowPagination,
            Autoplay = sliderSettings.Autoplay,
            AutoplayDelay = sliderSettings.AutoplayDelay,
            LazyLoading = sliderSettings.LazyLoading,
            ActiveStoreScopeConfiguration = storeScope
        };

        if (storeScope > 0)
        {
            model.ShowNavigation_OverrideForStore = await _settingService.SettingExistsAsync(sliderSettings, x => x.ShowNavigation, storeScope);
            model.Autoplay_OverrideForStore = await _settingService.SettingExistsAsync(sliderSettings, x => x.Autoplay, storeScope);
            model.AutoplayDelay_OverrideForStore = await _settingService.SettingExistsAsync(sliderSettings, x => x.AutoplayDelay, storeScope);
            model.LazyLoading_OverrideForStore = await _settingService.SettingExistsAsync(sliderSettings, x => x.LazyLoading, storeScope);
        }

        // Fermatigo: formulář mobilní verze vybraného snímku
        if (mobileSlide > 0)
        {
            var slide = (await GetSlidesForStoreAsync(storeScope)).FirstOrDefault(s => s.PictureId == mobileSlide);
            if (slide != null)
            {
                model.MobileEditModel = new SlidePictureModel
                {
                    PictureId = slide.PictureId,
                    TitleText = slide.TitleText,
                    AltText = slide.AltText,
                    LinkUrl = slide.LinkUrl,
                    MobilePictureId = slide.MobilePictureId,
                    Device = slide.Device
                };
                var picture = await _pictureService.GetPictureByIdAsync(slide.PictureId);
                model.MobileEditDesktopUrl = picture == null ? string.Empty : (await _pictureService.GetPictureUrlAsync(picture, 400)).Url;
            }
        }

        return View("~/Plugins/Widgets.Swiper/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        //load settings for a chosen store scope
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var sliderSettings = await _settingService.LoadSettingAsync<SwiperSettings>(storeScope);

        sliderSettings.ShowNavigation = model.ShowNavigation;
        sliderSettings.ShowPagination = model.ShowPagination;
        sliderSettings.Autoplay = model.Autoplay;
        sliderSettings.AutoplayDelay = model.AutoplayDelay;
        sliderSettings.LazyLoading = model.LazyLoading;

        /* We do not clear cache after each setting update.
         * This behavior can increase performance because cached settings will not be cleared 
         * and loaded from database after each update */
        await _settingService.SaveSettingOverridablePerStoreAsync(sliderSettings, x => x.ShowNavigation, model.ShowNavigation_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(sliderSettings, x => x.ShowPagination, model.ShowPagination_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(sliderSettings, x => x.Autoplay, model.Autoplay_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(sliderSettings, x => x.AutoplayDelay, model.AutoplayDelay_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(sliderSettings, x => x.LazyLoading, model.LazyLoading_OverrideForStore, storeScope, false);

        //now clear settings cache
        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }

    [IgnoreAntiforgeryToken]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    [HttpPost, ActionName("Configure")]
    [FormValueRequired("add-slide")]
    public virtual async Task<IActionResult> SlideAdd(SlidePictureModel model)
    {
        if (!ModelState.IsValid)
            return await Configure();

        //load settings for a chosen store scope
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var sliderSettings = await _settingService.LoadSettingAsync<SwiperSettings>(storeScope);

        var slides = await GetSlidesForStoreAsync(storeScope);

        // Fermatigo: nahraný jen obrázek pro mobil = snímek jen pro mobil s tímto obrázkem
        if (model.PictureId <= 0 && model.MobilePictureId > 0)
        {
            model.PictureId = model.MobilePictureId;
            model.MobilePictureId = 0;
            model.Device = 2;
            _notificationService.SuccessNotification("Snímek má jen obrázek pro mobil, uložil se jako „Jen mobil“.");
        }

        slides.Add(new()
        {
            PictureId = model.PictureId,
            AltText = model.AltText,
            TitleText = model.TitleText,
            LinkUrl = model.LinkUrl,
            MobilePictureId = model.MobilePictureId,
            Device = model.Device is >= 0 and <= 2 ? model.Device : 0
        });

        sliderSettings.Slides = JsonConvert.SerializeObject(slides);
        await _settingService.SaveSettingOverridablePerStoreAsync(sliderSettings, x => x.Slides, true, storeScope);

        return RedirectToAction(nameof(Configure));
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> SlideList(SlidesSearchModel slidesSearchModel)
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var slides = await GetSlidesForStoreAsync(storeScope);

        if (slides is null)
            return Json(new SlideListModel());

        var model = await new SlideListModel().PrepareToGridAsync(slidesSearchModel, slides.ToPagedList(slidesSearchModel), () =>
        {
            return slides
                .Where(s => s.PictureId != 0)
                .SelectAwait(async item =>
                {
                    var picture = (await _pictureService.GetPictureByIdAsync(item.PictureId))
                        ?? throw new Exception("Picture cannot be loaded");

                    var mobile = item.MobilePictureId > 0 ? await _pictureService.GetPictureByIdAsync(item.MobilePictureId) : null;
                    return new PublicSlideModel
                    {
                        PictureId = item.PictureId,
                        PictureUrl = (await _pictureService.GetPictureUrlAsync(picture, 200)).Url,
                        TitleText = item.TitleText,
                        AltText = item.AltText,
                        LinkUrl = item.LinkUrl,
                        MobilePictureId = item.MobilePictureId,
                        MobilePictureUrl = mobile == null ? string.Empty : (await _pictureService.GetPictureUrlAsync(mobile, 120)).Url,
                        Device = item.Device,
                        DeviceText = DeviceText(item.Device)
                    };
                });
        });

        return Json(model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public virtual async Task<IActionResult> SlideDelete(int pictureId)
    {
        //load settings for a chosen store scope
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();

        var slides = await GetSlidesForStoreAsync(storeScope);

        if (!slides?.Any() == true)
            return Json(slides);

        // Fermatigo: smazat i obrázek pro mobil
        var mobilePictureId = slides.FirstOrDefault(s => s.PictureId == pictureId)?.MobilePictureId ?? 0;
        if (slides.RemoveAll(s => s.PictureId == pictureId) == 0)
            return new NullJsonResult();
        if (mobilePictureId > 0 && await _pictureService.GetPictureByIdAsync(mobilePictureId) is { } mobilePicture)
            await _pictureService.DeletePictureAsync(mobilePicture);

        var pic = await _pictureService.GetPictureByIdAsync(pictureId);
        if (pic is null)
            return new NullJsonResult();

        await _pictureService.DeletePictureAsync(pic);

        var sliderSettings = await _settingService.LoadSettingAsync<SwiperSettings>(storeScope);

        if (!slides?.Any() == true)
        {
            await _settingService.DeleteSettingAsync(sliderSettings, setting => setting.Slides, storeScope);
        }
        else
        {
            sliderSettings.Slides = JsonConvert.SerializeObject(slides);
            await _settingService.SaveSettingOverridablePerStoreAsync(sliderSettings, x => x.Slides, true, storeScope);
        }

        return new NullJsonResult();
    }

    /// <summary>Fermatigo: uložení mobilní verze snímku (obrázek pro mobil a kde se snímek zobrazí)</summary>
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    [HttpPost, ActionName("Configure")]
    [FormValueRequired("save-mobile")]
    public virtual async Task<IActionResult> SlideMobileSave(SlidePictureModel model)
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var slides = await GetSlidesForStoreAsync(storeScope);
        var slide = slides.FirstOrDefault(s => s.PictureId == model.PictureId);
        if (slide == null)
        {
            _notificationService.ErrorNotification("Snímek nebyl nalezen.");
            return RedirectToAction(nameof(Configure));
        }

        // starý obrázek pro mobil, který se nahradil nebo odebral, smazat
        if (slide.MobilePictureId > 0 && slide.MobilePictureId != model.MobilePictureId
            && await _pictureService.GetPictureByIdAsync(slide.MobilePictureId) is { } old)
            await _pictureService.DeletePictureAsync(old);

        slide.MobilePictureId = model.MobilePictureId;
        slide.Device = model.Device is >= 0 and <= 2 ? model.Device : 0;

        var sliderSettings = await _settingService.LoadSettingAsync<SwiperSettings>(storeScope);
        sliderSettings.Slides = JsonConvert.SerializeObject(slides);
        await _settingService.SaveSettingOverridablePerStoreAsync(sliderSettings, x => x.Slides, true, storeScope);

        _notificationService.SuccessNotification("Mobilní verze snímku je uložená.");
        return RedirectToAction(nameof(Configure));
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public virtual async Task<IActionResult> SlideEdit(SlidePictureModel model)
    {
        //load settings for a chosen store scope
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();

        var slides = await GetSlidesForStoreAsync(storeScope);
        if (!slides?.Any() == true)
            return Content("No slides");

        //try to get a picture with the specified id
        var slide = slides.FirstOrDefault(s => s.PictureId == model.PictureId)
            ?? throw new ArgumentException("No slides found with the specified picture id");

        slide.TitleText = model.TitleText;
        slide.AltText = model.AltText;
        slide.LinkUrl = model.LinkUrl;

        var sliderSettings = await _settingService.LoadSettingAsync<SwiperSettings>(storeScope);
        sliderSettings.Slides = JsonConvert.SerializeObject(slides);
        await _settingService.SaveSettingOverridablePerStoreAsync(sliderSettings, x => x.Slides, true, storeScope);

        return new NullJsonResult();
    }

    #endregion
}