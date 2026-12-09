namespace Nop.Plugin.Misc.ThreePlusOne;

public static class ThreePlusOneDefaults
{
    /// <summary>Systémový název pluginu – musí sedět s plugin.json</summary>
    public const string SystemName = "Misc.ThreePlusOne";

    /// <summary>Popisek slevy z mezisoučtu v košíku a checkoutu</summary>
    public const string CartDiscountLabelResource = "ShoppingCart.Totals.SubTotalDiscount";

    /// <summary>Popisek slevy z mezisoučtu na detailu objednávky</summary>
    public const string OrderDiscountLabelResource = "Order.SubTotalDiscount";

    /// <summary>Jazyk, ve kterém nastavení pluginu přepisuje popisek slevy; ostatní jazyky mají vlastní překlad</summary>
    public const string LabelLanguageCulture = "cs-CZ";

    /// <summary>Firemní zelená – splněné kroky, ikona</summary>
    public const string DefaultAccentColor = "#A6CE38";

    /// <summary>Firemní tmavě modrá – text a obrysy</summary>
    public const string DefaultInkColor = "#001B54";

    /// <summary>Původní jádrový popisek – vrací se při odinstalaci</summary>
    public const string DefaultDiscountLabel = "Sleva";
}
