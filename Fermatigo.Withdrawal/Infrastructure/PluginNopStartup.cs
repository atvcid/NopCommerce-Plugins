using Fermatigo.Withdrawal.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;

namespace Fermatigo.Withdrawal.Infrastructure;

public class PluginNopStartup : INopStartup
{
    public int Order => 3000;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<WithdrawalService>();
        services.AddScoped<OrderCancelService>();
    }

    public void Configure(IApplicationBuilder application) { }
}
