using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Plugin.Misc.FreeShippingProgress.Services;

namespace Nop.Plugin.Misc.FreeShippingProgress.Infrastructure;

public class NopStartup : INopStartup
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IFreeShippingProgressService, FreeShippingProgressService>();

        // Kontroler nastavení si třídu pluginu vyžádá kvůli obnovení textů.
        // nopCommerce ji v kontejneru sám nevystavuje, bez tohoto řádku by se kontroler
        // nedal vytvořit a stránka nastavení by skončila interní chybou.
        services.AddScoped<FreeShippingProgressPlugin>();
    }

    public void Configure(IApplicationBuilder application) { }

    public int Order => 3000;
}
