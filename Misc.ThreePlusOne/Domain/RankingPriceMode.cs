namespace Nop.Plugin.Misc.ThreePlusOne.Domain;

/// <summary>
/// Podle jaké ceny se určuje pořadí "nejlevnějšího" kusu
/// </summary>
public enum RankingPriceMode
{
    /// <summary>
    /// Cena bez slev uplatněných kuponem. Trvalé katalogové akce (bez kuponu) se do ceny počítají.
    /// Doporučené nastavení – kupon nemůže změnit, který kus je vybrán jako zdarma.
    /// </summary>
    WithoutCouponDiscounts = 0,

    /// <summary>
    /// Čistá katalogová cena (Product.Price / množstevní sleva), bez jakýchkoli slev.
    /// </summary>
    WithoutAllDiscounts = 10
}
