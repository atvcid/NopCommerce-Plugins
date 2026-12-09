namespace Fermatigo.FreeGift.Domain;

public class GiftTier
{
    public decimal Threshold { get; set; }
    public int ProductId { get; set; }
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// 2.3.1: měna, ve které je Threshold zadaný (ISO kód, např. "EUR"). Prázdné = hlavní měna obchodu.
    /// Před porovnáním s košíkem se práh přepočte kurzem do hlavní měny.
    /// </summary>
    public string? Currency { get; set; }
}
