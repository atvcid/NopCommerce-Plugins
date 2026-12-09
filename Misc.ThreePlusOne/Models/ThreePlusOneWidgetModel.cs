namespace Nop.Plugin.Misc.ThreePlusOne.Models;

public class ThreePlusOneWidgetModel
{
    public bool Show { get; set; }

    public int BuyQuantity { get; set; }

    public int FreeQuantity { get; set; }

    public int EligibleUnits { get; set; }

    public int FreeUnits { get; set; }

    public int UnitsToNextFree { get; set; }

    public string DiscountAmount { get; set; } = string.Empty;

    public bool HasDiscount { get; set; }

    /// <summary>2.6.0: sleva za kusy zdarma v měně zákazníka (pro šablonu: přejmenování řádku slevy)</summary>
    public decimal DiscountAmountValue { get; set; }

    public List<string> FreeProductNames { get; set; } = new();

    /// <summary>2.2.0: kusy zdarma pro odečet PV v košíku (Id produktu → kusy), prázdné = neodečítat</summary>
    public Dictionary<int, int> PvFreeQuantities { get; set; } = new();

    /// <summary>2.11.0: řádky košíku s kusy zdarma (Id řádku → kusy), šablona u nich ukáže štítek</summary>
    public Dictionary<int, int> FreeCartItemQuantities { get; set; } = new();

    /// <summary>2.11.0: widget počítá z košíku (ne ze stránky produktu)</summary>
    public bool FromCart { get; set; }

    /// <summary>Ukázat název produktu zdarma, jinak obecný text (FreeTextVariant)</summary>
    public bool ShowFreeProductName { get; set; } = true;

    /// <summary>0 = "Jeden produkt máte zdarma", 1 = "Získali jste produkt zdarma"</summary>
    public int FreeTextVariant { get; set; }

    /// <summary>Vizuál po řádcích – jeden řádek = jedna skupina 3+1</summary>
    public List<List<ThreePlusOneSlotModel>> Rows { get; set; } = new();

    /// <summary>Kolik skupin se do vizuálu nevešlo (zobrazujeme max. pár řádků)</summary>
    public int HiddenGroups { get; set; }

    /// <summary>Kolik kompletních skupin už zákazník nasbíral</summary>
    public int CompletedGroups { get; set; }

    /// <summary>Aktuální skupina je plná – kus zdarma je nárokovaný</summary>
    public bool CurrentGroupComplete { get; set; }

    /// <summary>Banner má upozorňovat jemným pulzem</summary>
    public bool Pulse { get; set; }

    /// <summary>Zákazník dosáhl na dopravu zdarma</summary>
    public bool FreeShippingAchieved { get; set; }

    public string FreeShippingLabel { get; set; } = string.Empty;

    public string ShippingRowSelector { get; set; } = string.Empty;

    public string PlacementSelector { get; set; } = string.Empty;

    public string PlacementMode { get; set; } = "before";

    public string AccentColor { get; set; } = "#A6CE38";

    public string InkColor { get; set; } = "#001B54";

    /// <summary>Diagnostická hláška vykreslená jako HTML komentář (neviditelná pro zákazníka)</summary>
    public string Diagnostics { get; set; } = string.Empty;
}
