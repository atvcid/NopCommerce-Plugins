namespace Nop.Plugin.Misc.FreeShippingProgress.Infrastructure;

/// <summary>
/// Texty ukazatele dopravy zdarma. Ukládají se jako lokalizované zdroje, takže je lze
/// upravit zvlášť pro každý jazyk obchodu — přímo v nastavení pluginu, nebo v
/// Konfigurace → Jazyky → Textové zdroje.
/// </summary>
public static class WidgetTexts
{
    private const string Prefix = "Plugins.Misc.FreeShippingProgress.Public.";

    /// <summary>Text po dosažení hranice pro dopravu zdarma.</summary>
    public const string Achieved = Prefix + "Achieved";

    /// <summary>Text před dosažením; {0} nahradí zbývající částka.</summary>
    public const string Remaining = Prefix + "Remaining";

    /// <summary>Klíče v pořadí, v jakém se nabízejí v nastavení.</summary>
    public static readonly string[] Keys = { Achieved, Remaining };

    /// <summary>Popisek pole v nastavení pluginu.</summary>
    public static string Label(string key) => key == Achieved
        ? "Po dosažení dopravy zdarma"
        : "Před dosažením (částku vloží {0})";

    /// <summary>Kód jazyka → (klíč → překlad).</summary>
    public static readonly Dictionary<string, Dictionary<string, string>> ByLanguage =
        new(StringComparer.OrdinalIgnoreCase)
    {
        ["cs"] = new() { [Achieved] = "Doprava zdarma je vaše!",          [Remaining] = "Do dopravy zdarma zbývá {0}" },
        ["sk"] = new() { [Achieved] = "Doprava zadarmo je vaša!",          [Remaining] = "Do dopravy zadarmo zostáva {0}" },
        ["pl"] = new() { [Achieved] = "Masz darmową dostawę!",            [Remaining] = "Do darmowej dostawy brakuje {0}" },
        ["de"] = new() { [Achieved] = "Versandkostenfrei gesichert!",     [Remaining] = "Noch {0} bis zum kostenlosen Versand" },
        ["en"] = new() { [Achieved] = "You have free shipping!",          [Remaining] = "{0} away from free shipping" },
        ["ro"] = new() { [Achieved] = "Aveți transport gratuit!",         [Remaining] = "Mai sunt {0} până la transportul gratuit" },
        ["ru"] = new() { [Achieved] = "Доставка для вас бесплатна!",        [Remaining] = "До бесплатной доставки осталось {0}" },
        ["hu"] = new() { [Achieved] = "Ingyenes a szállítás!",            [Remaining] = "Még {0} az ingyenes szállításig" },
        ["it"] = new() { [Achieved] = "Spedizione gratuita ottenuta!",    [Remaining] = "Mancano {0} alla spedizione gratuita" },
        ["es"] = new() { [Achieved] = "¡Ya tiene envío gratis!",            [Remaining] = "Faltan {0} para el envío gratis" },
        ["lt"] = new() { [Achieved] = "Pristatymas Jums nemokamas!",      [Remaining] = "Iki nemokamo pristatymo trūksta {0}" },
    };

    /// <summary>Texty pro daný jazyk; neznámý jazyk dostane angličtinu.</summary>
    public static Dictionary<string, string> For(string languageCode)
        => ByLanguage.TryGetValue(languageCode ?? string.Empty, out var t) ? t : ByLanguage["en"];

    /// <summary>Z "cs-CZ" i ze SEO kódu udělá "cs".</summary>
    public static string TwoLetterCode(string? culture, string? seoCode)
    {
        if (!string.IsNullOrWhiteSpace(seoCode)) return seoCode.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(culture)) return string.Empty;
        var c = culture.Trim();
        var dash = c.IndexOf('-');
        return (dash > 0 ? c[..dash] : c).ToLowerInvariant();
    }
}
