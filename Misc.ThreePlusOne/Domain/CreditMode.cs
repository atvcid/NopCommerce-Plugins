namespace Nop.Plugin.Misc.ThreePlusOne.Domain;

/// <summary>
/// Jaká částka se odečte za kus zdarma
/// </summary>
public enum CreditMode
{
    /// <summary>
    /// Odečte se cena PŘED kuponovou slevou (rozhodovací cena). Kupon tak zákazníkovi
    /// vždy přinese reálnou úsporu navíc.
    /// </summary>
    BasePrice = 0,

    /// <summary>
    /// Odečte se skutečně placená cena daného kusu (po kuponu). Výběr nejlevnějšího kusu
    /// se i tak řídí cenou před kuponem. Nikdy se neodečte víc, než kolik kus reálně stojí.
    /// </summary>
    PaidPrice = 10,

    /// <summary>
    /// Akce 3+1 se nekombinuje s kuponem – pokud je v košíku uplatněný kupon, 3+1 se neaplikuje.
    /// </summary>
    NotCombinableWithCoupons = 20
}
