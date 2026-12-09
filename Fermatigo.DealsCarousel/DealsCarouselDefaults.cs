using Nop.Web.Framework.Infrastructure;

namespace Fermatigo.DealsCarousel;

public static class DealsCarouselDefaults
{
    public const string Title = "Zrovna v akci";

    public const string DefaultCategoryName = "AKCE";

    /// <summary>Bento dlaždice: první produkt velký, ostatní menší, poslední dlaždice vede do kategorie.</summary>
    /// <summary>Cookie s Id produktu, který byl naposledy ve velké dlaždici Bento.</summary>
    public const string FirstProductCookie = ".Fermatigo.DealsFirst";

    public const string LayoutBento = "bento";

    /// <summary>Bento potřebuje aspoň 5 produktů (velká dlaždice a čtyři menší vedle ní).</summary>
    public const int BentoMinProducts = 5;

    /// <summary>3D karusel jako v katalogu na fermatigo.world.</summary>
    public const string LayoutCoverflow = "coverflow";

    /// <summary>Vodorovný řádek karet posouvaný šipkami.</summary>
    public const string LayoutRow = "row";

    public static IReadOnlyDictionary<string, string> Layouts => new Dictionary<string, string>
    {
        [LayoutBento] = "Bento dlaždice (první produkt velký)",
        [LayoutCoverflow] = "3D karusel (jako katalog na fermatigo.world)",
        [LayoutRow] = "Řádek karet se šipkami"
    };

    /// <summary>Mezi kategoriemi a produkty na úvodní stránce.</summary>
    public static string WidgetZone => PublicWidgetZones.HomepageBeforeProducts;

    public static IReadOnlyDictionary<string, string> Zones => new Dictionary<string, string>
    {
        [PublicWidgetZones.HomepageTop] = "Nahoře",
        [PublicWidgetZones.HomepageBeforeCategories] = "Před kategoriemi",
        [PublicWidgetZones.HomepageBeforeProducts] = "Mezi kategoriemi a produkty",
        [PublicWidgetZones.HomepageBeforeBestSellers] = "Před nejprodávanějšími",
        [PublicWidgetZones.HomepageBottom] = "Dole"
    };
}
