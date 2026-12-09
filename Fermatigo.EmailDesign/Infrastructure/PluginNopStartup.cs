using Fermatigo.EmailDesign.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;
using Nop.Services.Messages;

namespace Fermatigo.EmailDesign.Infrastructure;

/// <summary>
/// Náhrada IMessageTokenProvider (tabulka položek v e-mailech). Registrace po jádru nopCommerce, takže platí tato.
/// Načítá se jen u nainstalovaného pluginu.
/// </summary>
public class PluginNopStartup : INopStartup
{
    public int Order => 3000;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IMessageTokenProvider, FwMessageTokenProvider>();
        // logické tokeny %Název.NotEmpty% pro podmínky v šablonách (text zákazníka do podmínek nepatří)
        services.AddScoped<ITokenizer, FwTokenizer>();
        // 2.1.0: vybrané výdejní místo nebo box v e-mailech a v poznámce objednávky
        services.AddScoped<PickupPointStore>();
    }

    public void Configure(IApplicationBuilder application) { }
}
