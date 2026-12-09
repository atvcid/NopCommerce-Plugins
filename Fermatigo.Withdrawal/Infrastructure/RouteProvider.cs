using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Fermatigo.Withdrawal.Infrastructure;

public class RouteProvider : IRouteProvider
{
    public int Priority => 1000;

    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        endpointRouteBuilder.MapControllerRoute(
            name: "Plugin.Fermatigo.Withdrawal.Configure",
            pattern: "Admin/FmWithdrawal/Configure",
            defaults: new { controller = "FmWithdrawal", action = "Configure", area = AreaNames.ADMIN });
    }
}
