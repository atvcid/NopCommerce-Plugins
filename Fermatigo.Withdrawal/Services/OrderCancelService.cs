using System.Globalization;
using System.Net;
using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;

namespace Fermatigo.Withdrawal.Services;

/// <summary>
/// Storno nezaplacené objednávky zákazníkem v Moje objednávky (od 2.1.0, dřív samostatný plugin Fermatigo.OrderCancel).
/// Storno je stejné volání jako tlačítko „Zrušit objednávku“ v administraci
/// (IOrderProcessingService.CancelOrderAsync s upozorněním zákazníka). E-shopu přijde e-mail
/// na adresu pro odstoupení od smlouvy (prázdná = výchozí e-mailový účet).
/// </summary>
public class OrderCancelService
{
    private readonly IOrderProcessingService _orderProcessingService;
    private readonly IOrderService _orderService;
    private readonly IAddressService _addressService;
    private readonly IQueuedEmailService _queuedEmailService;
    private readonly ISettingService _settingService;
    private readonly IStoreContext _storeContext;
    private readonly IWebHelper _webHelper;
    private readonly ILogger _logger;
    private readonly WithdrawalService _withdrawalService;

    public OrderCancelService(IOrderProcessingService orderProcessingService, IOrderService orderService,
        IAddressService addressService, IQueuedEmailService queuedEmailService, ISettingService settingService,
        IStoreContext storeContext, IWebHelper webHelper, ILogger logger, WithdrawalService withdrawalService)
    {
        _orderProcessingService = orderProcessingService;
        _orderService = orderService;
        _addressService = addressService;
        _queuedEmailService = queuedEmailService;
        _settingService = settingService;
        _storeContext = storeContext;
        _webHelper = webHelper;
        _logger = logger;
        _withdrawalService = withdrawalService;
    }

    /// <summary>Storno je zapnuté v nastavení pluginu.</summary>
    public async Task<bool> IsEnabledAsync()
        => (await _settingService.LoadSettingAsync<WithdrawalSettings>()).CancelEnabled;

    /// <summary>
    /// Vlastní objednávka zákazníka, nezaplacená (stav platby Čeká), ne dokončená ani zrušená.
    /// Na stavu dopravy nezáleží: nezaplacenou objednávku jde stornovat i po odeslání.
    /// </summary>
    public bool CanCancel(Order? order, Customer customer)
    {
        if (order == null || order.Deleted || order.CustomerId != customer.Id)
            return false;
        if (order.PaymentStatus != PaymentStatus.Pending)
            return false;
        if (order.OrderStatus is OrderStatus.Cancelled or OrderStatus.Complete)
            return false;
        return _orderProcessingService.CanCancelOrder(order);
    }

    public async Task CancelAsync(Order order)
    {
        await _orderProcessingService.CancelOrderAsync(order, true);
        await _orderService.InsertOrderNoteAsync(new OrderNote
        {
            OrderId = order.Id,
            Note = "Objednávku stornoval zákazník v Moje objednávky (plugin Fermatigo odstoupení od smlouvy).",
            DisplayToCustomer = false,
            CreatedOnUtc = DateTime.UtcNow
        });
        try
        {
            await NotifyStoreAsync(order);
        }
        catch (Exception ex)
        {
            await _logger.ErrorAsync($"Storno objednávky {order.CustomOrderNumber}: e-mail e-shopu se nepodařilo zařadit.", ex);
        }
    }

    private static string Enc(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);

    /// <summary>E-mail e-shopu o stornu přes frontu nopCommerce (QueuedEmail), stejně jako odstoupení.</summary>
    private async Task NotifyStoreAsync(Order order)
    {
        var account = await _withdrawalService.GetEmailAccountAsync();
        if (account == null)
            return;
        var recipient = await _withdrawalService.GetRecipientAsync();
        if (string.IsNullOrWhiteSpace(recipient))
            return;

        var store = await _storeContext.GetCurrentStoreAsync();
        var address = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
        var name = address == null ? string.Empty : $"{address.FirstName} {address.LastName}".Trim();
        var email = address?.Email ?? string.Empty;
        var cz = CultureInfo.GetCultureInfo("cs-CZ");
        var total = (order.OrderTotal * order.CurrencyRate).ToString("N2", cz) + " " + order.CustomerCurrencyCode;
        var created = order.CreatedOnUtc.ToLocalTime().ToString("d. M. yyyy H:mm", cz);

        string Row(string label, string value) =>
            $"<tr><td style=\"padding:4px 12px 4px 0;color:#666\">{Enc(label)}</td><td style=\"padding:4px 0\"><strong>{Enc(value)}</strong></td></tr>";

        var body = "<div style=\"font-family:Arial,sans-serif;font-size:14px;color:#222\">"
            + $"<p>Zákazník sám stornoval nezaplacenou objednávku v Moje objednávky na e-shopu {Enc(store.Name)}. "
            + "Objednávka je ve stavu Zrušeno, zákazníkovi odešlo upozornění podle šablony zpráv.</p>"
            + "<table style=\"border-collapse:collapse\">"
            + Row("Objednávka", order.CustomOrderNumber)
            + Row("Vytvořena", created)
            + Row("Zákazník", string.IsNullOrEmpty(name) ? "neuvedeno" : name)
            + Row("E-mail", string.IsNullOrEmpty(email) ? "neuvedeno" : email)
            + Row("Celkem", total)
            + Row("Platba", order.PaymentMethodSystemName ?? string.Empty)
            + Row("Doprava", order.ShippingMethod ?? string.Empty)
            + "</table>"
            + $"<p><a href=\"{_webHelper.GetStoreLocation()}Admin/Order/Edit/{order.Id}\">Otevřít objednávku v administraci</a></p>"
            + "</div>";

        await _queuedEmailService.InsertQueuedEmailAsync(new QueuedEmail
        {
            PriorityId = (int)QueuedEmailPriority.High,
            From = account.Email,
            FromName = account.DisplayName,
            To = recipient,
            ToName = store.Name,
            ReplyTo = string.IsNullOrEmpty(email) ? null : email,
            ReplyToName = string.IsNullOrEmpty(email) ? null : name,
            Subject = $"Storno objednávky {order.CustomOrderNumber} zákazníkem" + (string.IsNullOrEmpty(name) ? string.Empty : $", {name}"),
            Body = body,
            CreatedOnUtc = DateTime.UtcNow,
            EmailAccountId = account.Id
        });
    }
}
