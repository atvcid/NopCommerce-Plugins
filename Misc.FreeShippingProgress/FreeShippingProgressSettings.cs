using Nop.Core.Configuration;

namespace Nop.Plugin.Misc.FreeShippingProgress;

public class FreeShippingProgressSettings : ISettings
{
    /// <summary>JSON slovník: ISO kód země → minimální hodnota košíku pro dopravu zdarma.</summary>
    public string ThresholdsJson { get; set; } =
        "{\"CZ\":1490}";

    /// <summary>Výchozí práh pokud země není v ThresholdsJson.</summary>
    public decimal DefaultThreshold { get; set; } = 1490m;

    /// <summary>
    /// Pravidla dopravy zdarma (od 2.1.0): JSON pole [{"Country":"CZ","Currency":"CZK","Amount":1490}, …].
    /// Částka je v měně pravidla, prázdná měna = hlavní měna obchodu. Když je prázdné,
    /// použije se starší ThresholdsJson (částky v hlavní měně obchodu).
    /// </summary>
    public string ThresholdRulesJson { get; set; } = string.Empty;

    /// <summary>Měna výchozího prahu (ostatní země). Prázdná = hlavní měna obchodu.</summary>
    public string DefaultCurrencyCode { get; set; } = string.Empty;

    public bool ShowInCart        { get; set; } = true;
    public bool ShowInFlyoutCart  { get; set; } = true;
    public bool ShowOnProductPage { get; set; } = false;
    public bool AnimateOnLoad     { get; set; } = true;
    public bool IsEnabled { get; set; } = true;
    public string ProgressColor   { get; set; } = "#22c55e";
    public string SuccessColor    { get; set; } = "#16a34a";
}
