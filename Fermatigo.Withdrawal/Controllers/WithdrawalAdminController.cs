using Fermatigo.Withdrawal.Models;
using Fermatigo.Withdrawal.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Services.Configuration;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Fermatigo.Withdrawal.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class FmWithdrawalController : BasePluginController
{
    private const string ViewPath = "~/Plugins/Fermatigo.Withdrawal/Views/Admin/Configure.cshtml";

    private readonly ISettingService _settingService;
    private readonly IPermissionService _permissionService;
    private readonly INotificationService _notificationService;
    private readonly WithdrawalService _service;
    private readonly IWebHelper _webHelper;

    public FmWithdrawalController(
        ISettingService settingService,
        IPermissionService permissionService,
        INotificationService notificationService,
        WithdrawalService service,
        IWebHelper webHelper)
    {
        _settingService = settingService;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _service = service;
        _webHelper = webHelper;
    }

    private async Task<ConfigurationModel> BuildModelAsync()
    {
        var s = await _settingService.LoadSettingAsync<WithdrawalSettings>();
        return new ConfigurationModel
        {
            Enabled = s.Enabled,
            CancelEnabled = s.CancelEnabled,
            RecipientEmail = s.RecipientEmail,
            ComplaintUrl = s.ComplaintUrl,
            WithdrawalDays = s.WithdrawalDays,
            DefaultRecipient = (await _service.GetEmailAccountAsync())?.Email ?? "(žádný e-mailový účet)",
            PageUrl = _webHelper.GetStoreLocation() + WithdrawalDefaults.PagePath
        };
    }

    public async Task<IActionResult> Configure()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();
        return View(ViewPath, await BuildModelAsync());
    }

    [HttpPost, ActionName("Configure")]
    public async Task<IActionResult> ConfigurePost(ConfigurationModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var s = await _settingService.LoadSettingAsync<WithdrawalSettings>();
        s.Enabled = model.Enabled;
        s.CancelEnabled = model.CancelEnabled;
        s.RecipientEmail = (model.RecipientEmail ?? string.Empty).Trim();
        s.ComplaintUrl = (model.ComplaintUrl ?? string.Empty).Trim();
        s.WithdrawalDays = model.WithdrawalDays is > 0 and < 366 ? model.WithdrawalDays : 14;
        await _settingService.SaveSettingAsync(s);

        _notificationService.SuccessNotification("Nastavení odstoupení od smlouvy a storna je uložené.");
        return await Configure();
    }
}
