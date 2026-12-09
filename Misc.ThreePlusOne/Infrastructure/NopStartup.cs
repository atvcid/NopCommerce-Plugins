using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Plugin.Misc.ThreePlusOne.Services;
using Nop.Services.Orders;

namespace Nop.Plugin.Misc.ThreePlusOne.Infrastructure;

public class NopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IThreePlusOneService, ThreePlusOneService>();

        //2.10.0: výpočet objednávky nenahrazujeme, ale rozšíříme ten, který je registrovaný
        //(jádro nebo jiný plugin, např. Hierix). Proto běžíme až po všech ostatních (Order).
        var last = services.LastOrDefault(s => s.ServiceType == typeof(IOrderTotalCalculationService));
        var baseType = last?.ImplementationType ?? typeof(OrderTotalCalculationService);
        var lifetime = last?.Lifetime ?? ServiceLifetime.Scoped;

        Type implementation;
        try
        {
            if (last != null && last.ImplementationType == null)
                throw new InvalidOperationException("Výpočet je registrovaný továrnou, nejde rozšířit.");
            implementation = ThreePlusOneTypeBuilder.Build(baseType);
        }
        catch (Exception ex)
        {
            //nouzově původní chování (jen jádro + 3+1)
            System.Diagnostics.Trace.TraceWarning("ThreePlusOne: " + ex.Message + " Použije se vlastní výpočet.");
            implementation = typeof(ThreePlusOneOrderTotalCalculationService);
        }

        foreach (var d in services.Where(s => s.ServiceType == typeof(IOrderTotalCalculationService)).ToList())
            services.Remove(d);
        services.Add(new ServiceDescriptor(typeof(IOrderTotalCalculationService), implementation, lifetime));
    }

    public void Configure(IApplicationBuilder application) { }

    //až po všech ostatních pluginech (jádro má 2000)
    public int Order => 100000;
}
