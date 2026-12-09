namespace Fermatigo.Withdrawal;

public static class WithdrawalDefaults
{
    public const string SystemName = "Fermatigo.Withdrawal";

    /// <summary>Adresa stránky s formulářem. Šablona na ni odkazuje z patičky.</summary>
    public const string PagePath = "odstoupeni-od-smlouvy";

    /// <summary>Výchozí cíl odkazu „Jak reklamovat“ (stránka Doprava a vrácení), když v nastavení není jiný (od 2.1.0).</summary>
    public const string ComplaintPath = "/shipping-returns";

    public const string ResourcePrefix = "Plugins.Fermatigo.Withdrawal.";
}
