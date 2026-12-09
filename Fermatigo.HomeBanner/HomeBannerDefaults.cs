using Nop.Core.Caching;
using Nop.Web.Framework.Infrastructure;

namespace Fermatigo.HomeBanner;

public static class HomeBannerDefaults
{
    public const string SystemName = "Fermatigo.HomeBanner";
    public const string ResourcePrefix = "Plugins.Fermatigo.HomeBanner";
    public const string ViewRoot = "~/Plugins/Fermatigo.HomeBanner/Views/";

    public const int IntervalMs = 6000;
    public const int TransitionMs = 800;
    public const string AccentColor = "#f5c542";
    public const int MobileBreakpoint = 640;

    /// <summary>Kde se banner zobrazí (0 = všude, 1 = jen počítač a tablet, 2 = jen mobil).</summary>
    public static IReadOnlyDictionary<int, string> Devices => new Dictionary<int, string>
    {
        [0] = "Všude",
        [1] = "Jen počítač a tablet",
        [2] = "Jen mobil"
    };

    public static string WidgetZone => PublicWidgetZones.HomepageTop;

    public static IReadOnlyDictionary<string, string> Zones => new Dictionary<string, string>
    {
        [PublicWidgetZones.HomepageTop] = "Nahoře",
        [PublicWidgetZones.HomepageBeforeCategories] = "Před kategoriemi",
        [PublicWidgetZones.HomepageBeforeProducts] = "Mezi kategoriemi a produkty",
        [PublicWidgetZones.HomepageBeforeBestSellers] = "Před nejprodávanějšími",
        [PublicWidgetZones.HomepageBottom] = "Dole"
    };

    public const string CachePrefix = "Fermatigo.homebanner.";

    /// <summary>{0}: id obrázku, {1}: zabezpečené připojení</summary>
    public static CacheKey PictureUrlKey => new(CachePrefix + "pictureurl-{0}-{1}", CachePrefix);
}
