using Nop.Core.Domain.Orders;
using Nop.Services.Customers;
using Nop.Services.Events;
using Nop.Services.Orders;

namespace Fermatigo.EmailDesign.Services;

/// <summary>
/// 2.1.0: po dokončení objednávky přesune vybrané výdejní místo od zákazníka k objednávce
/// (pro další e-maily, např. o odeslání zásilky) a zapíše ho do poznámky objednávky, kterou vidí administrace.
/// </summary>
public class PickupPointOrderConsumer : IConsumer<OrderPlacedEvent>
{
    private readonly ICustomerService _customerService;
    private readonly IOrderService _orderService;
    private readonly PickupPointStore _store;

    public PickupPointOrderConsumer(ICustomerService customerService, IOrderService orderService, PickupPointStore store)
    {
        _customerService = customerService;
        _orderService = orderService;
        _store = store;
    }

    public async Task HandleEventAsync(OrderPlacedEvent eventMessage)
    {
        var order = eventMessage.Order;
        var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
        if (customer == null)
            return;
        var point = await _store.ZakaznikAsync(customer, order.StoreId);
        if (point == null)
            return;
        await _store.UlozZakaznikoviAsync(customer, null, order.StoreId);
        if (!PickupPointStore.PatriK(point, order))
            return;
        await _store.UlozObjednavceAsync(order, point);
        await _orderService.InsertOrderNoteAsync(new OrderNote
        {
            OrderId = order.Id,
            Note = $"{PickupPointStore.Popisek("cs")}: {point.Text}",
            DisplayToCustomer = false,
            CreatedOnUtc = DateTime.UtcNow
        });
    }
}
