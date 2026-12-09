using Nop.Web.Framework.Infrastructure;

namespace Fermatigo.ProductMarks;

public static class ProductMarksDefaults
{
    public const string SystemName = "Fermatigo.ProductMarks";

    public const string PictogramAttributeName = "Piktogramy";

    public const string BadgeAttributeName = "Štítky";

    public const string NewBadgeName = "Novinka";

    /// <summary>Atribut specifikace pro druhý řádek pod názvem na kartě produktu.</summary>
    public const string SubtitleAttributeName = "Podnázev na kartě";

    /// <summary>Možnost, kterou nopCommerce u typu Vlastní text vyžaduje; text se píše do hodnoty u produktu.</summary>
    public const string SubtitleCustomOption = "vlastní text";

    public const string IconsPath = "/Plugins/Fermatigo.ProductMarks/Content/icons/";

    /// <summary>Výchozí piktogramy: název možnosti a soubor ikony dodaný s pluginem.</summary>
    public static IReadOnlyList<(string Name, string Icon)> DefaultPictograms => new List<(string, string)>
    {
        //ikony z grafiky Fermatigo World (PiktogramyProducts-02, zelený kruh), vegan zatím původní
        ("Bez použití mléčných surovin", "bez-mlecnych-surovin.png"),
        ("Receptura rostlinného původu", "rostlinna-receptura.png"),
        ("Bez GMO", "bez-gmo.png"),
        ("Bez histaminových surovin", "bez-histaminu.png"),
        ("Bez lepkových surovin", "bez-lepku.png"),
        ("Vhodné pro vegany", "vegan.svg"),
        ("Bez přidaného cukru", "bez-pridaneho-cukru.png")
    };

    /// <summary>Výchozí štítky na kartách produktů.</summary>
    public static IReadOnlyList<string> DefaultBadges => new List<string> { "3+1", NewBadgeName, "Top", "Výhodné balení" };

    /// <summary>Ikona pro piktogram, ke kterému není nahraný obrázek ani výchozí ikona.</summary>
    public const string FallbackIcon = "obecny.svg";

    public static string ProductBoxZone => PublicWidgetZones.ProductBoxAddinfoBefore;

    public static string BeforePicturesZone => PublicWidgetZones.ProductDetailsBeforePictures;

    public static string AfterPicturesZone => PublicWidgetZones.ProductDetailsAfterPictures;

    /// <summary>Normalizace názvu pro CSS třídu štítku a hledání výchozí ikony.</summary>
    public static string Slug(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;
        var normalized = text.Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (var ch in normalized)
        {
            var cat = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == System.Globalization.UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsLetterOrDigit(ch))
                sb.Append(ch);
            else if (sb.Length > 0 && sb[^1] != '-')
                sb.Append('-');
        }
        return sb.ToString().Trim('-');
    }
}
