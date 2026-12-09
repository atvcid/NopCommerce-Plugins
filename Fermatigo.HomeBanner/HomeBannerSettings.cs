using Nop.Core.Configuration;

namespace Fermatigo.HomeBanner;

public class HomeBannerSettings : ISettings
{
    public bool Enabled { get; set; } = true;

    /// <summary>Jak dlouho je banner vidět, než přijde další (ms).</summary>
    public int IntervalMs { get; set; } = HomeBannerDefaults.IntervalMs;

    /// <summary>Délka animace posunu (ms).</summary>
    public int TransitionMs { get; set; } = HomeBannerDefaults.TransitionMs;

    /// <summary>Barva aktivního popisku a ukazatele průběhu.</summary>
    public string AccentColor { get; set; } = HomeBannerDefaults.AccentColor;

    /// <summary>Do této šířky okna (px) se použijí obrázky pro mobil.</summary>
    public int MobileBreakpoint { get; set; } = HomeBannerDefaults.MobileBreakpoint;

    /// <summary>Pozastavit při najetí myší.</summary>
    public bool PauseOnHover { get; set; } = true;

    /// <summary>Popisky nad ukazatelem průběhu (na mobilu se schovají vždy).</summary>
    public bool ShowLabels { get; set; } = true;

    public string WidgetZone { get; set; } = HomeBannerDefaults.WidgetZone;

    /// <summary>Bannery jako JSON (seznam <see cref="Domain.BannerSlide"/>).</summary>
    public string? Slides { get; set; }
}
