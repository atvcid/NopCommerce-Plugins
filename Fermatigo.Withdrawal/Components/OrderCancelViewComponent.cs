using Fermatigo.Withdrawal.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;

namespace Fermatigo.Withdrawal.Components;

/// <summary>
/// Na stránkách Moje objednávky (Order/CustomerOrders) a Detail objednávky (Order/Details) vloží
/// seznam objednávek, které jde stornovat, a skript, který k nim přidá tlačítko Stornovat.
/// </summary>
public class OrderCancelViewComponent : NopViewComponent
{
    private readonly IWorkContext _workContext;
    private readonly IStoreContext _storeContext;
    private readonly ICustomerService _customerService;
    private readonly IOrderService _orderService;
    private readonly ILocalizationService _localizationService;
    private readonly OrderCancelService _orderCancelService;

    public OrderCancelViewComponent(IWorkContext workContext, IStoreContext storeContext, ICustomerService customerService,
        IOrderService orderService, ILocalizationService localizationService, OrderCancelService orderCancelService)
    {
        _workContext = workContext;
        _storeContext = storeContext;
        _customerService = customerService;
        _orderService = orderService;
        _localizationService = localizationService;
        _orderCancelService = orderCancelService;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var controller = RouteData.Values["controller"]?.ToString();
        var action = RouteData.Values["action"]?.ToString();
        if (!string.Equals(controller, "Order", StringComparison.OrdinalIgnoreCase)
            || !(string.Equals(action, "CustomerOrders", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(action, "Details", StringComparison.OrdinalIgnoreCase)))
            return Content(string.Empty);

        if (!await _orderCancelService.IsEnabledAsync())
            return Content(string.Empty);

        var customer = await _workContext.GetCurrentCustomerAsync();
        if (!await _customerService.IsRegisteredAsync(customer))
            return Content(string.Empty);

        var store = await _storeContext.GetCurrentStoreAsync();
        var orders = await _orderService.SearchOrdersAsync(storeId: store.Id, customerId: customer.Id);
        var ids = orders.Where(o => _orderCancelService.CanCancel(o, customer)).Select(o => o.Id).ToList();
        if (!ids.Any())
            return Content(string.Empty);

        var model = new Dictionary<string, object>
        {
            ["ids"] = ids,
            ["button"] = await _localizationService.GetResourceAsync(WithdrawalDefaults.ResourcePrefix + "Cancel.Button"),
            ["confirm"] = await _localizationService.GetResourceAsync(WithdrawalDefaults.ResourcePrefix + "Cancel.Confirm"),
            ["error"] = await _localizationService.GetResourceAsync(WithdrawalDefaults.ResourcePrefix + "Cancel.Error")
        };
        return View("~/Plugins/Fermatigo.Withdrawal/Views/Public/Storno.cshtml", model);
    }
}
