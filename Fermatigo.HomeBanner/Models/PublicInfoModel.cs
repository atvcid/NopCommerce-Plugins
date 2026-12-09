namespace Fermatigo.HomeBanner.Models;

public record PublicInfoModel
{
    public int IntervalMs { get; set; }
    public int TransitionMs { get; set; }
    public string AccentColor { get; set; } = HomeBannerDefaults.AccentColor;
    public int MobileBreakpoint { get; set; }
    public bool PauseOnHover { get; set; }
    public bool ShowLabels { get; set; }
    public IList<PublicSlideModel> Slides { get; set; } = new List<PublicSlideModel>();
}

public record PublicSlideModel
{
    public string PictureUrl { get; set; } = string.Empty;
    public string MobilePictureUrl { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? AltText { get; set; }
    public string? LinkUrl { get; set; }
    public bool OpenInNewWindow { get; set; }

    /// <summary>all, desktop nebo mobile</summary>
    public string Device { get; set; } = "all";

    /// <summary>První banner pro počítač: načíst hned s vysokou prioritou.</summary>
    public bool FirstDesktop { get; set; }

    /// <summary>První banner pro mobil: načíst hned s vysokou prioritou.</summary>
    public bool FirstMobile { get; set; }
}
