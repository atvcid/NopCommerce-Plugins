namespace Nop.Plugin.Misc.ThreePlusOne.Services;

/// <summary>
/// Výsledek výpočtu akce 3+1
/// </summary>
public class ThreePlusOneResult
{
    /// <summary>Počet kusů v košíku, které spadají do akce</summary>
    public int EligibleUnits { get; set; }

    /// <summary>Počet kusů, které zákazník dostane zdarma</summary>
    public int FreeUnits { get; set; }

    /// <summary>Kolik kusů chybí do dalšího kusu zdarma (0 = právě dosaženo)</summary>
    public int UnitsToNextFree { get; set; }

    /// <summary>Sleva bez DPH – tuto hodnotu přebírá výpočet objednávky</summary>
    public decimal DiscountAmountExclTax { get; set; }

    /// <summary>Sleva včetně DPH – jen pro zobrazení</summary>
    public decimal DiscountAmountInclTax { get; set; }

    /// <summary>Názvy produktů, které jdou zdarma (pro zobrazení v košíku)</summary>
    public List<string> FreeProductNames { get; set; } = new();

    /// <summary>2.2.0: produkty zdarma a počet jejich kusů zdarma (Id produktu → kusy)</summary>
    public Dictionary<int, int> FreeProductQuantities { get; set; } = new();

    /// <summary>2.11.0: řádky košíku s kusy zdarma (ShoppingCartItem.Id → kusy), pro štítek v košíku</summary>
    public Dictionary<int, int> FreeCartItemQuantities { get; set; } = new();

    /// <summary>Velikost skupiny (kup + zdarma), tj. 4 u akce 3+1</summary>
    public int GroupSize { get; set; }

    /// <summary>Kolik kusů je zaplněno v právě rozpracované skupině</summary>
    public int UnitsInCurrentGroup { get; set; }

    /// <summary>Jednotlivé kusy v akci v pořadí, jak jsou v košíku – pro vizuál</summary>
    public List<ThreePlusOneUnitInfo> Units { get; set; } = new();

    /// <summary>Akce je aktivní a v košíku je aspoň jeden kus ze zapojené kategorie</summary>
    public bool HasEligibleItems => EligibleUnits > 0;
}
