using Fermatigo.FreeGift.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Infrastructure;

namespace Fermatigo.FreeGift.Infrastructure;

public class PluginNopStartup : INopStartup
{
    public int Order => 3000;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<FreeGiftService>();
        services.AddScoped<GiftLocalizationService>();

        // 2.3.0: dárek v košíku za GiftPrice (1 Kč), rozdíl jako sleva „Ušetřili jste“.
        services.AddScoped<Nop.Services.Orders.IShoppingCartService, GiftShoppingCartService>();

        // Kontrola dárku před košíkem a před každým krokem pokladny.
        services.AddScoped<GiftCheckoutFilter>();
        services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
            options.Filters.AddService<GiftCheckoutFilter>());

        // Dárkový produkt nejde vložit do košíku tlačítkem Koupit (od 2.2.0).
        services.AddScoped<GiftAddToCartFilter>();
        services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options =>
            options.Filters.AddService<GiftAddToCartFilter>());
    }

    public void Configure(IApplicationBuilder application) { }
}
