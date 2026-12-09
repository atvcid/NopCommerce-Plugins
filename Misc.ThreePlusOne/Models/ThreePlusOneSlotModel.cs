namespace Nop.Plugin.Misc.ThreePlusOne.Models;

/// <summary>
/// Jedno políčko ve vizuálu naplnění akce (3 placená + 1 zdarma)
/// </summary>
public class ThreePlusOneSlotModel
{
    /// <summary>Políčko je zaplněné produktem z košíku</summary>
    public bool Filled { get; set; }

    /// <summary>Poslední políčko ve skupině – to je ten kus zdarma</summary>
    public bool IsFreeSlot { get; set; }

    /// <summary>Název produktu do tooltipu</summary>
    public string ProductName { get; set; } = string.Empty;
}
