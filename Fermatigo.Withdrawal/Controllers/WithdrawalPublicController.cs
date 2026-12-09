using System.Net.Mail;
using System.Text.RegularExpressions;
using Fermatigo.Withdrawal.Models;
using Fermatigo.Withdrawal.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Security;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Fermatigo.Withdrawal.Controllers;

/// <summary>
/// Stránka „Odstoupení od smlouvy“ ve dvou krocích: vyplnění a kontrola s tlačítkem
/// „Potvrdit odstoupení od smlouvy“. Přihlášenému zákazníkovi předvyplní jméno, e-mail
/// a nabídne jeho objednávky; nic z toho ale nevyžaduje (formulář funguje i pro hosty).
/// </summary>
[Route(WithdrawalDefaults.PagePath)]
public class WithdrawalPublicController : BasePluginController
{
    private const string ViewForm = "~/Plugins/Fermatigo.Withdrawal/Views/Public/Index.cshtml";
    private const string ViewDone = "~/Plugins/Fermatigo.Withdrawal/Views/Public/Done.cshtml";

    private readonly ISettingService _settingService;
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly ICustomerService _customerService;
    private readonly IOrderService _orderService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly ILocalizationService _localizationService;
    private readonly WithdrawalService _service;
    private readonly CaptchaSettings _captchaSettings;
    private readonly IWebHelper _webHelper;

    public WithdrawalPublicController(
        ISettingService settingService,
        IWorkContext workContext,
        IStoreContext storeContext,
        ICustomerService customerService,
        IOrderService orderService,
        IDateTimeHelper dateTimeHelper,
        ILocalizationService localizationService,
        WithdrawalService service,
        CaptchaSettings captchaSettings,
        IWebHelper webHelper)
    {
        _settingService = settingService;
        _workContext = workContext;
        _storeContext = storeContext;
        _customerService = customerService;
        _orderService = orderService;
        _dateTimeHelper = dateTimeHelper;
        _localizationService = localizationService;
        _service = service;
        _captchaSettings = captchaSettings;
        _webHelper = webHelper;
    }

    private async Task<WithdrawalModel> FillAsync(WithdrawalModel model, bool prefill)
    {
        var settings = await _settingService.LoadSettingAsync<WithdrawalSettings>();
        model.WithdrawalDays = settings.WithdrawalDays > 0 ? settings.WithdrawalDays : 14;
        model.ComplaintUrl = string.IsNullOrWhiteSpace(settings.ComplaintUrl) ? WithdrawalDefaults.ComplaintPath : settings.ComplaintUrl;
        model.StoreEmail = await _service.GetRecipientAsync();
        model.ShowCaptcha = _captchaSettings.Enabled;

        var customer = await _workContext.GetCurrentCustomerAsync();
        if (await _customerService.IsRegisteredAsync(customer))
        {
            if (prefill)
            {
                model.FullName ??= (await _customerService.GetCustomerFullNameAsync(customer)).Trim();
                model.Email ??= customer.Email;
                model.Phone ??= customer.Phone;
            }
            var store = await _storeContext.GetCurrentStoreAsync();
            var orders = await _orderService.SearchOrdersAsync(storeId: store.Id, customerId: customer.Id, pageSize: 10);
            foreach (var o in orders)
            {
                var created = await _dateTimeHelper.ConvertToUserTimeAsync(o.CreatedOnUtc, DateTimeKind.Utc);
                model.CustomerOrders.Add((o.CustomOrderNumber, created.ToString("d. M. yyyy")));
            }
        }
        return model;
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>Jednořádkové pole: bez řídicích znaků a konců řádků, oříznuté na danou délku.</summary>
    private static string? Line(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var t = Regex.Replace(s, @"[\p{Cc}\p{Cf}]+", " ").Trim();
        if (t.Length > max) t = t[..max].Trim();
        return t.Length == 0 ? null : t;
    }

    /// <summary>Víceřádkové pole: bez řídicích znaků kromě konce řádku, oříznuté na danou délku.</summary>
    private static string? Text(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var t = Regex.Replace(s.Replace("\r\n", "\n").Replace('\r', '\n'), @"[^\P{Cc}\n]+|\p{Cf}+", " ").Trim();
        if (t.Length > max) t = t[..max].Trim();
        return t.Length == 0 ? null : t;
    }

    // jméno a číslo objednávky jdou do předmětu e-mailu: žádné odkazy ani značky
    private static readonly Regex LinkLike = new(@"://|www\.|[<>]|https?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex OrderNumberOk = new(@"^[\p{L}\p{Nd}#/_.\- ]{1,40}$", RegexOptions.CultureInvariant);

    private async Task<bool> ValidateAsync(WithdrawalModel m)
    {
        // délky a znaky se hlídají tady na serveru (atributy StringLength na modelu se nevyhodnocují,
        // maxlength v prohlížeči robota nezastaví)
        m.FullName = Line(m.FullName, 100); m.Email = Line(m.Email, 200); m.Phone = Line(m.Phone, 50);
        m.OrderNumber = Line(m.OrderNumber, 100); m.OrderDate = Line(m.OrderDate, 100); m.Items = Text(m.Items, 2000);
        m.BankAccount = Line(m.BankAccount, 100); m.Reason = Text(m.Reason, 4000);

        var required = await _localizationService.GetResourceAsync(WithdrawalDefaults.ResourcePrefix + "Required");
        if (m.FullName is null || LinkLike.IsMatch(m.FullName)) m.Errors["FullName"] = required;
        if (m.OrderNumber is null || !OrderNumberOk.IsMatch(m.OrderNumber)) m.Errors["OrderNumber"] = required;
        if (m.Email is null) m.Errors["Email"] = required;
        else if (!MailAddress.TryCreate(m.Email, out var addr) || !addr.Host.Contains('.')
                 || !string.Equals(addr.Address, m.Email, StringComparison.Ordinal)
                 || m.Email.IndexOfAny(new[] { ' ', ',', ';', '<', '>', '(', ')', '[', ']', '"' }) >= 0
                 || !CommonHelper.IsValidEmail(m.Email))
            m.Errors["Email"] = await _localizationService.GetResourceAsync(WithdrawalDefaults.ResourcePrefix + "EmailInvalid");
        return m.Errors.Count == 0;
    }

    private async Task<bool> EnabledAsync() => (await _settingService.LoadSettingAsync<WithdrawalSettings>()).Enabled;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        if (!await EnabledAsync()) return NotFound();
        return View(ViewForm, await FillAsync(new WithdrawalModel(), prefill: true));
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    [ValidateCaptcha]
    public async Task<IActionResult> Index(WithdrawalModel model, bool captchaValid)
    {
        if (!await EnabledAsync()) return NotFound();

        // robot vyplnil skryté pole: tváříme se, že je hotovo, nic neodešleme
        if (!string.IsNullOrEmpty(model.Website))
            return RedirectToAction(nameof(Done));

        var step = model.Step;
        model.Errors.Clear();
        var valid = await ValidateAsync(model);

        if (step == "edit" || !valid)
        {
            model.Step = "form";
            return View(ViewForm, await FillAsync(model, prefill: false));
        }

        if (step != "confirm")
        {
            model.Step = "review";
            return View(ViewForm, await FillAsync(model, prefill: false));
        }

        // CAPTCHA obchodu (Konfigurace → Nastavení → Obecná nastavení → CAPTCHA), když je zapnutá
        if (_captchaSettings.Enabled && !captchaValid)
        {
            model.Step = "review";
            model.Errors["Captcha"] = await _localizationService.GetResourceAsync("Common.WrongCaptchaMessage");
            return View(ViewForm, await FillAsync(model, prefill: false));
        }

        // nejvýš několik odeslání za hodinu na jednu adresu a z jedné IP adresy
        if (!WithdrawalLimiter.TryAcquire(_webHelper.GetCurrentIpAddress(), model.Email!))
        {
            model.Step = "review";
            model.SendFailed = true;
            return View(ViewForm, await FillAsync(model, prefill: false));
        }

        var language = await _workContext.GetWorkingLanguageAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();
        var sentAt = await _service.SendAsync(model, language, await _customerService.IsRegisteredAsync(customer) ? customer : null);
        if (sentAt is null)
        {
            model.Step = "review";
            model.SendFailed = true;
            return View(ViewForm, await FillAsync(model, prefill: false));
        }

        TempData["fw_odst_email"] = model.Email;
        TempData["fw_odst_sent"] = sentAt;
        TempData["fw_odst_order"] = model.OrderNumber;
        return RedirectToAction(nameof(Done));
    }

    [HttpGet("odeslano")]
    public async Task<IActionResult> Done()
    {
        if (!await EnabledAsync()) return NotFound();
        var email = TempData["fw_odst_email"] as string;
        if (string.IsNullOrEmpty(email))
            return RedirectToAction(nameof(Index));
        return View(ViewDone, new WithdrawalDoneModel
        {
            Email = email,
            SentAt = TempData["fw_odst_sent"] as string ?? string.Empty,
            OrderNumber = TempData["fw_odst_order"] as string ?? string.Empty
        });
    }
}
