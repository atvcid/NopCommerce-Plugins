using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Fermatigo.ProductMarks.Infrastructure;

public class RouteProvider : IRouteProvider
{
    public int Priority => 1000;

    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Fermatigo.ProductMarks.Configure",
            pattern: "Admin/FmMarks/Configure",
            defaults: new { controller = "FmMarks", action = "Configure", area = AreaNames.ADMIN });
    }
}
