using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Fermatigo.FreeGift.Infrastructure;

public class RouteProvider : IRouteProvider
{
    public int Priority => 1000;

    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Fermatigo.FreeGift.Configure",
            pattern: "Admin/FmFreeGift/Configure",
            defaults: new { controller = "FmFreeGift", action = "Configure", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Fermatigo.FreeGift.Status",
            pattern: "plugins/fm-freegift/status",
            defaults: new { controller = "GiftPublic", action = "Status" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Fermatigo.FreeGift.Tiers",
            pattern: "plugins/fm-freegift/tiers",
            defaults: new { controller = "GiftPublic", action = "Tiers" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Fermatigo.FreeGift.SyncCart",
            pattern: "plugins/fm-freegift/sync-cart",
            defaults: new { controller = "GiftPublic", action = "SyncCart" });
    }
}
