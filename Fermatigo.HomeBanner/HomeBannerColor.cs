using System.Text.RegularExpressions;

namespace Fermatigo.HomeBanner;

public static partial class HomeBannerColor
{
    [GeneratedRegex("^#(?:[0-9a-fA-F]{3}|[0-9a-fA-F]{6})$")]
    private static partial Regex HexColor();

    /// <summary>Jen barva ve tvaru #rgb nebo #rrggbb, jinak výchozí (hodnota jde do stylu stránky).</summary>
    public static string Sanitize(string? value)
    {
        var v = value?.Trim() ?? string.Empty;
        return HexColor().IsMatch(v) ? v : HomeBannerDefaults.AccentColor;
    }
}
