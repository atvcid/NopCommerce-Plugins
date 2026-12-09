using System.ComponentModel.DataAnnotations;

namespace Fermatigo.Withdrawal.Models;

/// <summary>Údaje formuláře. Povinné jsou jen jméno, e-mail a číslo objednávky (identifikace smlouvy).</summary>
public class WithdrawalModel
{
    [StringLength(200)] public string? FullName { get; set; }
    [StringLength(200)] public string? Email { get; set; }
    [StringLength(50)] public string? Phone { get; set; }
    [StringLength(100)] public string? OrderNumber { get; set; }
    [StringLength(100)] public string? OrderDate { get; set; }
    [StringLength(2000)] public string? Items { get; set; }
    [StringLength(100)] public string? BankAccount { get; set; }
    [StringLength(4000)] public string? Reason { get; set; }

    /// <summary>Past na roboty, skryté pole. Člověk ho nevyplní.</summary>
    public string? Website { get; set; }

    /// <summary>form = vyplňování, review = kontrola před potvrzením.</summary>
    public string Step { get; set; } = "form";

    public Dictionary<string, string> Errors { get; set; } = new();
    public List<(string Number, string Date)> CustomerOrders { get; set; } = new();
    public int WithdrawalDays { get; set; } = 14;
    public string ComplaintUrl { get; set; } = string.Empty;
    public bool SendFailed { get; set; }
    public bool ShowCaptcha { get; set; }
    public string StoreEmail { get; set; } = string.Empty;
}

public class WithdrawalDoneModel
{
    public string Email { get; set; } = string.Empty;
    public string SentAt { get; set; } = string.Empty;
    public string OrderNumber { get; set; } = string.Empty;
}
