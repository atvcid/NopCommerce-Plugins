using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Fermatigo.HomeBanner.Models;

/// <summary>Stránka nastavení: obecné volby, seznam bannerů a formulář jednoho banneru.
/// Pole banneru jsou na nejvyšší úrovni, aby editor obrázků nopCommerce dostal jednoduché jméno pole.</summary>
public record ConfigurationModel : BaseNopModel
{
    // ---- obecné nastavení
    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".Enabled")]
    public bool Enabled { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".IntervalMs")]
    public int IntervalMs { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".TransitionMs")]
    public int TransitionMs { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".AccentColor")]
    public string? AccentColor { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".MobileBreakpoint")]
    public int MobileBreakpoint { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".PauseOnHover")]
    public bool PauseOnHover { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".ShowLabels")]
    public bool ShowLabels { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".WidgetZone")]
    public string? WidgetZone { get; set; }

    public IList<SelectListItem> AvailableZones { get; set; } = new List<SelectListItem>();

    // ---- seznam bannerů
    public IList<SlideRowModel> Slides { get; set; } = new List<SlideRowModel>();

    // ---- formulář banneru (SlideId 0 = nový)
    public int SlideId { get; set; }

    [UIHint("Picture")]
    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".PictureId")]
    public int PictureId { get; set; }

    [UIHint("Picture")]
    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".MobilePictureId")]
    public int MobilePictureId { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".Title")]
    public string? Title { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".AltText")]
    public string? AltText { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".LinkUrl")]
    public string? LinkUrl { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".OpenInNewWindow")]
    public bool OpenInNewWindow { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".Device")]
    public int Device { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".LanguageId")]
    public int LanguageId { get; set; }

    [NopResourceDisplayName(HomeBannerDefaults.ResourcePrefix + ".Published")]
    public bool Published { get; set; } = true;

    public IList<SelectListItem> AvailableDevices { get; set; } = new List<SelectListItem>();
    public IList<SelectListItem> AvailableLanguages { get; set; } = new List<SelectListItem>();
}

public record SlideRowModel
{
    public int Id { get; set; }
    public string? PictureUrl { get; set; }
    public string? MobilePictureUrl { get; set; }
    public string? Title { get; set; }
    public string? AltText { get; set; }
    public string? LinkUrl { get; set; }
    public string? DeviceText { get; set; }
    public string? LanguageText { get; set; }
    public bool Published { get; set; }
}
