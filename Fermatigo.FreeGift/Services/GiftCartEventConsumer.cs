using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Events;
using Nop.Services.Events;
using Nop.Services.Logging;

namespace Fermatigo.FreeGift.Services;

/// <summary>
/// Hlídá dárek na serveru: po každé změně košíku (přidání, změna množství, odebrání položky)
/// srovná dárkový řádek podle skutečného nároku. Dřív to dělal jen skript na stránce košíku,
/// takže šlo dárek získat a zboží pak odebrat, zvýšit jeho množství nebo ho koupit zvlášť.
/// </summary>
public class GiftCartEventConsumer :
    IConsumer<EntityInsertedEvent<ShoppingCartItem>>,
    IConsumer<EntityUpdatedEvent<ShoppingCartItem>>,
    IConsumer<EntityDeletedEvent<ShoppingCartItem>>
{
    private readonly FreeGiftService _service;
    private readonly FermatigoFreeGiftSettings _settings;
    private readonly IWorkContext _workContext;
    private readonly ILogger _logger;

    public GiftCartEventConsumer(FreeGiftService service, FermatigoFreeGiftSettings settings,
        IWorkContext workContext, ILogger logger)
    {
        _service = service;
        _settings = settings;
        _workContext = workContext;
        _logger = logger;
    }

    public Task HandleEventAsync(EntityInsertedEvent<ShoppingCartItem> e) => SyncAsync(e.Entity);
    public Task HandleEventAsync(EntityUpdatedEvent<ShoppingCartItem> e) => SyncAsync(e.Entity);
    public Task HandleEventAsync(EntityDeletedEvent<ShoppingCartItem> e) => SyncAsync(e.Entity);

    private async Task SyncAsync(ShoppingCartItem item)
    {
        // Vlastní změny synchronizace (vložení a odebrání dárku) znovu nezpracováváme.
        if (FreeGiftService.InSync) return;
        if (!_settings.Enabled || !_settings.AutoAddToCart) return;
        if (item == null || item.ShoppingCartTypeId != (int)ShoppingCartType.ShoppingCart) return;

        try
        {
            // Jen košík právě obsluhovaného zákazníka. Úpravy cizích košíků (administrace,
            // plánované úlohy) necháváme být, ty se srovnají při příští návštěvě zákazníka.
            var customer = await _workContext.GetCurrentCustomerAsync();
            if (customer == null || customer.Id != item.CustomerId) return;

            await _service.SyncCartAsync();
        }
        catch (Exception ex)
        {
            // Chyba dárku nesmí zablokovat práci s košíkem.
            await _logger.WarningAsync("Fermatigo.FreeGift: synchronizace dárku po změně košíku selhala.", ex);
        }
    }
}
