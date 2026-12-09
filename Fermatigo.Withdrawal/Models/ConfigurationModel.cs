using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Fermatigo.Withdrawal.Models;

public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Fermatigo.Withdrawal.Admin.Enabled")]
    public bool Enabled { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.Withdrawal.Admin.CancelEnabled")]
    public bool CancelEnabled { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.Withdrawal.Admin.RecipientEmail")]
    public string? RecipientEmail { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.Withdrawal.Admin.ComplaintUrl")]
    public string? ComplaintUrl { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.Withdrawal.Admin.WithdrawalDays")]
    public int WithdrawalDays { get; set; }

    public string DefaultRecipient { get; set; } = string.Empty;
    public string PageUrl { get; set; } = string.Empty;
}
