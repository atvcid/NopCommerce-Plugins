using System.Globalization;
using System.Net;
using System.Text;
using Fermatigo.Withdrawal.Models;
using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Orders;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;

namespace Fermatigo.Withdrawal.Services;

/// <summary>
/// Odeslání odstoupení: e-mail správci, potvrzení o přijetí zákazníkovi (kopie odstoupení,
/// datum a čas odeslání, § 1830a OZ) a interní poznámka u objednávky, pokud ji najdeme
/// a e-mail sedí. E-maily jdou přes frontu nopCommerce (QueuedEmail) a výchozí e-mailový účet.
/// </summary>
public class WithdrawalService
{
    private readonly ISettingService _settingService;
    private readonly IEmailAccountService _emailAccountService;
    private readonly IQueuedEmailService _queuedEmailService;
    private readonly EmailAccountSettings _emailAccountSettings;
    private readonly IOrderService _orderService;
    private readonly IAddressService _addressService;
    private readonly ICustomerService _customerService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly ILocalizationService _localizationService;
    private readonly IStoreContext _storeContext;
    private readonly IWebHelper _webHelper;
    private readonly ILogger _logger;

    public WithdrawalService(
        ISettingService settingService,
        IEmailAccountService emailAccountService,
        IQueuedEmailService queuedEmailService,
        EmailAccountSettings emailAccountSettings,
        IOrderService orderService,
        IAddressService addressService,
        ICustomerService customerService,
        IDateTimeHelper dateTimeHelper,
        ILocalizationService localizationService,
        IStoreContext storeContext,
        IWebHelper webHelper,
        ILogger logger)
    {
        _settingService = settingService;
        _emailAccountService = emailAccountService;
        _queuedEmailService = queuedEmailService;
        _emailAccountSettings = emailAccountSettings;
        _orderService = orderService;
        _addressService = addressService;
        _customerService = customerService;
        _dateTimeHelper = dateTimeHelper;
        _localizationService = localizationService;
        _storeContext = storeContext;
        _webHelper = webHelper;
        _logger = logger;
    }

    public async Task<EmailAccount?> GetEmailAccountAsync()
    {
        var account = await _emailAccountService.GetEmailAccountByIdAsync(_emailAccountSettings.DefaultEmailAccountId);
        return account ?? (await _emailAccountService.GetAllEmailAccountsAsync()).FirstOrDefault();
    }

    public async Task<string> GetRecipientAsync()
    {
        var settings = await _settingService.LoadSettingAsync<WithdrawalSettings>();
        if (!string.IsNullOrWhiteSpace(settings.RecipientEmail))
            return settings.RecipientEmail.Trim();
        return (await GetEmailAccountAsync())?.Email ?? string.Empty;
    }

    /// <summary>Objednávka podle čísla, jen když e-mail sedí na zákazníka nebo fakturační adresu.</summary>
    public async Task<Order?> FindOrderAsync(string orderNumber, string email, Customer? currentCustomer)
    {
        var number = orderNumber.Trim().TrimStart('#');
        var order = await _orderService.GetOrderByCustomOrderNumberAsync(number);
        if (order is null && int.TryParse(number, out var id))
            order = await _orderService.GetOrderByIdAsync(id);
        if (order is null || order.Deleted)
            return null;

        if (currentCustomer is not null && order.CustomerId == currentCustomer.Id)
            return order;
        var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
        if (string.Equals(customer?.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
            return order;
        var billing = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
        if (string.Equals(billing?.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
            return order;
        return null;
    }

    private static string Enc(string? s) => WebUtility.HtmlEncode(s ?? string.Empty).Replace("\r\n", "<br>").Replace("\n", "<br>");

    private static string Table(IEnumerable<(string Label, string? Value)> rows, string notProvided)
    {
        var sb = new StringBuilder("<table cellpadding=\"6\" cellspacing=\"0\" style=\"border-collapse:collapse;font-family:Arial,sans-serif;font-size:14px\">");
        foreach (var (label, value) in rows)
        {
            var v = string.IsNullOrWhiteSpace(value) ? "<em style=\"color:#888\">" + Enc(notProvided) + "</em>" : Enc(value);
            sb.Append("<tr><td style=\"border-bottom:1px solid #eee;color:#555;vertical-align:top\">")
              .Append(Enc(label)).Append("</td><td style=\"border-bottom:1px solid #eee;color:#001B54\"><strong>")
              .Append(v).Append("</strong></td></tr>");
        }
        return sb.Append("</table>").ToString();
    }

    /// <summary>Vrátí text data a času odeslání v jazyce zákazníka, nebo null při chybě.</summary>
    public async Task<string?> SendAsync(WithdrawalModel m, Language language, Customer? currentCustomer)
    {
        try
        {
            var account = await GetEmailAccountAsync();
            var recipient = await GetRecipientAsync();
            if (account is null || string.IsNullOrWhiteSpace(recipient))
            {
                await _logger.ErrorAsync("Fermatigo.Withdrawal: chybí e-mailový účet nebo adresa pro odstoupení.");
                return null;
            }

            var store = await _storeContext.GetCurrentStoreAsync();
            var nowUtc = DateTime.UtcNow;
            var local = await _dateTimeHelper.ConvertToUserTimeAsync(nowUtc, DateTimeKind.Utc);
            CultureInfo culture;
            try { culture = new CultureInfo(language.LanguageCulture); } catch { culture = CultureInfo.InvariantCulture; }
            var sentAt = local.ToString("d", culture) + " " + local.ToString("HH:mm:ss", culture);
            var sentAtCs = local.ToString("d. M. yyyy HH:mm:ss", CultureInfo.InvariantCulture);

            async Task<string> T(string key) => await _localizationService.GetResourceAsync(WithdrawalDefaults.ResourcePrefix + key, language.Id);

            var order = await FindOrderAsync(m.OrderNumber ?? string.Empty, m.Email ?? string.Empty, currentCustomer);

            // potvrzení zákazníkovi v jeho jazyce
            // Ověřená adresa = přihlášený zákazník, nebo e-mail sedí na objednávku. Jen na ni jde kopie
            // všech vyplněných údajů. Neověřená adresa (objednávka nenalezena nebo nesouhlasí e-mail)
            // dostane potvrzení bez volných textů, aby formulář nešel zneužít k posílání cizího textu
            // na libovolnou adresu jménem obchodu. Obchod dostane vždy úplné znění.
            // 2.1.1: přihlášený zákazník je ověřený jen se svou vlastní adresou, jinak by si mohl vyplnit cizí
            // e-mail a poslat na něj text jménem obchodu. Datum objednávky (volný text) jen ověřené adrese.
            var verified = order is not null
                           || (currentCustomer is not null && !string.IsNullOrWhiteSpace(currentCustomer.Email)
                               && string.Equals(currentCustomer.Email.Trim(), (m.Email ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));
            var customerRows = new List<(string, string?)>
            {
                (await T("Name"), m.FullName),
                (await T("Email"), m.Email),
                (await T("Order"), m.OrderNumber)
            };
            if (verified)
            {
                customerRows.Add((await T("OrderDate"), m.OrderDate));
                customerRows.Insert(2, (await T("Phone"), m.Phone));
                customerRows.Add((await T("Items"), string.IsNullOrWhiteSpace(m.Items) ? null : m.Items));
                customerRows.Add((await T("Account"), m.BankAccount));
                customerRows.Add((await T("Reason"), m.Reason));
            }
            customerRows.Add((await T("Mail.SentAt"), sentAt));
            var customerBody = "<div style=\"font-family:Arial,sans-serif;font-size:14px;color:#222\">"
                + "<p>" + Enc(await T("Mail.Intro")) + "</p>"
                + "<h3 style=\"color:#001B54;font-size:16px\">" + Enc(await T("Title")) + "</h3>"
                + Table(customerRows, await T("Mail.NotProvided"))
                + "<p>" + Enc(await T("Mail.Outro")) + "</p>"
                + "<p>" + Enc(store.Name) + "<br>" + Enc(recipient) + "</p></div>";

            // e-mail správci česky, s informací o nalezené objednávce
            var adminRows = new List<(string, string?)>
            {
                ("Jméno a příjmení", m.FullName),
                ("E-mail", m.Email),
                ("Telefon", m.Phone),
                ("Číslo objednávky", m.OrderNumber),
                ("Datum objednání nebo převzetí", m.OrderDate),
                ("Které zboží vrací", string.IsNullOrWhiteSpace(m.Items) ? "celá objednávka" : m.Items),
                ("Číslo účtu pro vrácení peněz", m.BankAccount),
                ("Důvod nebo poznámka", m.Reason),
                ("Jazyk zákazníka", language.Name),
                ("Datum a čas odeslání", sentAtCs),
                ("Potvrzení zákazníkovi", verified ? "úplná kopie údajů" : "zkrácené (adresa není ověřená), bez zboží, účtu, telefonu a poznámky"),
                ("Objednávka v e-shopu", order is null
                    ? "nenalezena nebo nesouhlasí e-mail, ověřte ručně"
                    : $"nalezena, ID {order.Id}, vytvořena {(await _dateTimeHelper.ConvertToUserTimeAsync(order.CreatedOnUtc, DateTimeKind.Utc)):d. M. yyyy}")
            };
            var adminLink = order is null ? string.Empty
                : $"<p><a href=\"{_webHelper.GetStoreLocation()}Admin/Order/Edit/{order.Id}\">Otevřít objednávku v administraci</a></p>";
            var adminBody = "<div style=\"font-family:Arial,sans-serif;font-size:14px;color:#222\">"
                + "<p>Zákazník odstoupil od smlouvy přes formulář na e-shopu " + Enc(store.Name) + ". Zákazníkovi odešlo automatické potvrzení o přijetí.</p>"
                + Table(adminRows, "neuvedeno") + adminLink + "</div>";

            await _queuedEmailService.InsertQueuedEmailAsync(new QueuedEmail
            {
                PriorityId = (int)QueuedEmailPriority.High,
                From = account.Email,
                FromName = account.DisplayName,
                To = recipient,
                ToName = store.Name,
                ReplyTo = m.Email,
                ReplyToName = m.FullName,
                Subject = $"Odstoupení od smlouvy: objednávka {m.OrderNumber}, {m.FullName}",
                Body = adminBody,
                CreatedOnUtc = nowUtc,
                EmailAccountId = account.Id
            });

            await _queuedEmailService.InsertQueuedEmailAsync(new QueuedEmail
            {
                PriorityId = (int)QueuedEmailPriority.High,
                From = account.Email,
                FromName = account.DisplayName,
                To = m.Email,
                ToName = m.FullName,
                ReplyTo = recipient,
                ReplyToName = store.Name,
                Subject = string.Format(await T("Mail.Subject"), m.OrderNumber),
                Body = customerBody,
                CreatedOnUtc = nowUtc,
                EmailAccountId = account.Id
            });

            if (order is not null)
            {
                await _orderService.InsertOrderNoteAsync(new OrderNote
                {
                    OrderId = order.Id,
                    Note = $"Zákazník odstoupil od smlouvy přes formulář na e-shopu ({sentAtCs}). Zboží: "
                        + (string.IsNullOrWhiteSpace(m.Items) ? "celá objednávka" : m.Items)
                        + (string.IsNullOrWhiteSpace(m.BankAccount) ? string.Empty : $". Účet pro vrácení: {m.BankAccount}")
                        + (string.IsNullOrWhiteSpace(m.Reason) ? string.Empty : $". Poznámka: {m.Reason}"),
                    DisplayToCustomer = false,
                    CreatedOnUtc = nowUtc
                });
            }

            return sentAt;
        }
        catch (Exception ex)
        {
            await _logger.ErrorAsync("Fermatigo.Withdrawal: odeslání odstoupení selhalo.", ex);
            return null;
        }
    }
}
