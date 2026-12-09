using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Fermatigo.DealsCarousel.Infrastructure;

public class RouteProvider : IRouteProvider
{
    public int Priority => 1000;

    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Fermatigo.DealsCarousel.Configure",
            pattern: "Admin/FmDeals/Configure",
            defaults: new { controller = "FmDeals", action = "Configure", area = AreaNames.ADMIN });
    }
}
