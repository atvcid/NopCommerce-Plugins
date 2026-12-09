using Nop.Core.Configuration;

namespace Fermatigo.Withdrawal;

/// <summary>
/// Klíče v tabulce Setting mají tvar "withdrawalsettings.&lt;vlastnost&gt;".
/// Šablona čte <see cref="Enabled"/> podle klíče "withdrawalsettings.enabled" a jen tehdy ukáže tlačítko v patičce.
/// </summary>
public class WithdrawalSettings : ISettings
{
    /// <summary>Hlavní vypínač stránky i tlačítka v patičce.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Storno nezaplacené objednávky zákazníkem v Moje objednávky (od 2.1.0).</summary>
    public bool CancelEnabled { get; set; } = true;

    /// <summary>Kam poslat odstoupení a e-mail o stornu. Prázdné = adresa výchozího e-mailového účtu obchodu.</summary>
    public string RecipientEmail { get; set; } = string.Empty;

    /// <summary>Odkaz pro reklamace (vadné zboží). Prázdné = stránka Doprava a vrácení (/shipping-returns).</summary>
    public string ComplaintUrl { get; set; } = string.Empty;

    /// <summary>Lhůta pro odstoupení ve dnech, jen pro text na stránce.</summary>
    public int WithdrawalDays { get; set; } = 14;
}
