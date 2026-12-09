using Nop.Core.Caching;
using Nop.Core.Domain.Configuration;
using Nop.Core.Domain.Media;
using Nop.Core.Events;
using Nop.Services.Events;

namespace Fermatigo.HomeBanner.Infrastructure;

/// <summary>Po změně nastavení nebo obrázku zahodí uložené adresy obrázků banneru.</summary>
public class CacheEventConsumer :
    IConsumer<EntityInsertedEvent<Setting>>,
    IConsumer<EntityUpdatedEvent<Setting>>,
    IConsumer<EntityDeletedEvent<Setting>>,
    IConsumer<EntityUpdatedEvent<Picture>>,
    IConsumer<EntityDeletedEvent<Picture>>
{
    private readonly IStaticCacheManager _staticCacheManager;

    public CacheEventConsumer(IStaticCacheManager staticCacheManager)
    {
        _staticCacheManager = staticCacheManager;
    }

    private Task ClearAsync() => _staticCacheManager.RemoveByPrefixAsync(HomeBannerDefaults.CachePrefix);

    public Task HandleEventAsync(EntityInsertedEvent<Setting> eventMessage) => ClearAsync();
    public Task HandleEventAsync(EntityUpdatedEvent<Setting> eventMessage) => ClearAsync();
    public Task HandleEventAsync(EntityDeletedEvent<Setting> eventMessage) => ClearAsync();
    public Task HandleEventAsync(EntityUpdatedEvent<Picture> eventMessage) => ClearAsync();
    public Task HandleEventAsync(EntityDeletedEvent<Picture> eventMessage) => ClearAsync();
}
