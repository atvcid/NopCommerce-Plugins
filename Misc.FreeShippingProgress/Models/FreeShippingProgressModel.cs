namespace Nop.Plugin.Misc.FreeShippingProgress.Models;

public class FreeShippingProgressModel
{
    public decimal CartTotal       { get; set; }
    public decimal Threshold       { get; set; }
    public decimal Remaining       { get; set; }
    public int     PercentComplete { get; set; }
    public bool    IsAchieved      { get; set; }
    public string  CurrencySymbol  { get; set; } = string.Empty;
    public string  CountryCode     { get; set; } = string.Empty;
    public string  ProgressColor   { get; set; } = "#22c55e";
    public string  SuccessColor    { get; set; } = "#16a34a";
    public bool    AnimateOnLoad   { get; set; } = true;
}

public class ConfigureModel
{
    public bool    IsEnabled         { get; set; }
    public string  ThresholdsJson    { get; set; } = string.Empty;
    public decimal DefaultThreshold  { get; set; }
    public string? ThresholdRulesJson  { get; set; }
    public string? DefaultCurrencyCode { get; set; }

    /// <summary>Země obchodu pro výběr v tabulce (ISO kód → název).</summary>
    public List<KeyValuePair<string, string>> AvailableCountries { get; set; } = new();

    /// <summary>Měny obchodu (kód). První je hlavní měna obchodu.</summary>
    public List<string> AvailableCurrencies { get; set; } = new();

    public string PrimaryCurrencyCode { get; set; } = string.Empty;
    public bool    ShowInCart        { get; set; }
    public bool    ShowInFlyoutCart  { get; set; }
    public bool    ShowOnProductPage { get; set; }
    public bool    AnimateOnLoad     { get; set; }
    public string  ProgressColor     { get; set; } = string.Empty;
    public string  SuccessColor      { get; set; } = string.Empty;

    /// <summary>Texty ukazatele — jedna sada polí na každý jazyk obchodu.</summary>
    public List<LanguageTextsModel> LanguageTexts { get; set; } = new();
}

/// <summary>
/// Texty pro jeden jazyk. Řetězce jsou nullable schválně: projekt běží s zapnutým
/// Nullable a ASP.NET Core by non-nullable řetězci doplnil pravidlo „povinné",
/// takže prázdné pole by tiše zablokovalo odeslání celého formuláře.
/// </summary>
public class LanguageTextsModel
{
    public int     LanguageId { get; set; }
    public string? LanguageName { get; set; }

    /// <summary>Text po dosažení hranice.</summary>
    public string? Achieved { get; set; }

    /// <summary>Text před dosažením; {0} nahradí zbývající částka.</summary>
    public string? Remaining { get; set; }
}
