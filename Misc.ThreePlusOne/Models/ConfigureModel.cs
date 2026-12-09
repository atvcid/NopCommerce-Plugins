using Microsoft.AspNetCore.Mvc.Rendering;

namespace Nop.Plugin.Misc.ThreePlusOne.Models;

public class ConfigureModel
{
    public bool IsEnabled { get; set; }

    public string CategoryIds { get; set; } = string.Empty;

    public bool IncludeSubCategories { get; set; }

    public int BuyQuantity { get; set; }

    public int FreeQuantity { get; set; }

    public int MaxFreeItemsPerOrder { get; set; }

    public int RankingPriceModeId { get; set; }

    public int CreditModeId { get; set; }

    public bool ShowWidgetInCart { get; set; }

    public string CartWidgetZone { get; set; } = string.Empty;

    public bool PulseWhenEligible { get; set; }

    public bool RewriteShippingRow { get; set; }

    public string FreeShippingLabel { get; set; } = "Zdarma";

    public decimal FreeShippingThreshold { get; set; }

    public string ShippingRowSelector { get; set; } = string.Empty;

    public string PlacementSelector { get; set; } = string.Empty;

    public string PlacementMode { get; set; } = "before";

    public bool ShowWidgetOnProductPage { get; set; }

    public bool ShowFreeProductName { get; set; } = true;

    public bool ExcludeFreeItemsFromPv { get; set; }

    public bool UseDemoPv { get; set; } = true;

    public bool ShowPvBadgeInCatalog { get; set; }

    public bool IgnoreOtherOrderTotalDiscount { get; set; }

    public decimal MinimumPaymentWithRewardPoints { get; set; }

    public string PrimaryCurrencyCode { get; set; } = "CZK";

    /// <summary>Minimální doplatek v ostatních měnách (kód měny → částka, null = přepočíst z hlavní měny)</summary>
    public List<CurrencyMinimumModel> CurrencyMinimums { get; set; } = new();

    public class CurrencyMinimumModel
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool Published { get; set; }
        public decimal? Amount { get; set; }
        /// <summary>Kolik je výchozí minimum hlavní měny v této měně (nápověda)</summary>
        public decimal Converted { get; set; }
    }

    public int FreeTextVariant { get; set; }

    public string SubTotalDiscountLabel { get; set; } = "Sleva 3+1";

    public bool EmitDiagnostics { get; set; }

    public string AccentColor { get; set; } = "#A6CE38";

    public string InkColor { get; set; } = "#001B54";

    public IList<SelectListItem> AvailableCategories { get; set; } = new List<SelectListItem>();

    #region Diagnostika

    /// <summary>Je plugin zapsaný mezi aktivními widgety? Bez toho se boxy nevykreslí.</summary>
    public bool WidgetIsActive { get; set; }

    /// <summary>Počet kategorií, které se z nastavení skutečně rozbalily (včetně podkategorií)</summary>
    public int ResolvedCategoryCount { get; set; }

    /// <summary>Výsledek výpočtu nad košíkem právě přihlášeného admina – rychlý smoke test</summary>
    public string CartDiagnostics { get; set; } = string.Empty;

    #endregion
}
