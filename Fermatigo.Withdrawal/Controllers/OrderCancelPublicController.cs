using Fermatigo.Withdrawal.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Services.Customers;
using Nop.Services.Logging;
using Nop.Services.Orders;

namespace Fermatigo.Withdrawal.Controllers;

[Route("plugins/fw-storno")]
public class OrderCancelPublicController : Controller
{
    private readonly IWorkContext _workContext;
    private readonly IOrderService _orderService;
    private readonly ICustomerService _customerService;
    private readonly ICustomerActivityService _customerActivityService;
    private readonly OrderCancelService _orderCancelService;

    public OrderCancelPublicController(IWorkContext workContext, IOrderService orderService, ICustomerService customerService,
        ICustomerActivityService customerActivityService, OrderCancelService orderCancelService)
    {
        _workContext = workContext;
        _orderService = orderService;
        _customerService = customerService;
        _customerActivityService = customerActivityService;
        _orderCancelService = orderCancelService;
    }

    [HttpPost("{orderId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int orderId)
    {
        Response.Headers["Cache-Control"] = "no-store";
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (!await _orderCancelService.IsEnabledAsync() || !await _customerService.IsRegisteredAsync(customer))
            return Json(new { ok = false });

        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (!_orderCancelService.CanCancel(order, customer))
            return Json(new { ok = false });

        await _orderCancelService.CancelAsync(order!);
        await _customerActivityService.InsertActivityAsync(customer, "EditOrder",
            $"Zákazník stornoval objednávku č. {order!.CustomOrderNumber}", order);
        return Json(new { ok = true });
    }
}
