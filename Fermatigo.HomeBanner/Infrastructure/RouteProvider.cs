using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Fermatigo.HomeBanner.Infrastructure;

public class RouteProvider : IRouteProvider
{
    public int Priority => 1000;

    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Fermatigo.HomeBanner.Admin",
            pattern: "Admin/FmHomeBanner/{action=Configure}/{id?}",
            defaults: new { controller = "FmHomeBanner", area = AreaNames.ADMIN });
    }
}
