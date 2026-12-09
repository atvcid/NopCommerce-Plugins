using Nop.Core;
using Nop.Core.Domain.Cms;
using Nop.Plugin.Misc.ThreePlusOne.Components;
using Nop.Plugin.Misc.ThreePlusOne.Domain;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Misc.ThreePlusOne;

public class ThreePlusOnePlugin : BasePlugin, IWidgetPlugin
{
    private readonly ILocalizationService _localizationService;
    private readonly ISettingService _settingService;
    private readonly IWebHelper _webHelper;
    private readonly WidgetSettings _widgetSettings;

    public ThreePlusOnePlugin(ILocalizationService localizationService,
        ISettingService settingService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings)
    {
        _localizationService = localizationService;
        _settingService = settingService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
    }

    //nopCommerce 4.80 i 4.90: vrací Type, ne string
    public Type GetWidgetViewComponent(string widgetZone)
        => typeof(ThreePlusOneViewComponent);

    public Task<IList<string>> GetWidgetZonesAsync()
    {
        return Task.FromResult<IList<string>>(new List<string>
        {
            //všechny kandidátské zóny v košíku – kterou použít se řídí nastavením,
            //protože každé téma je má jinde
            PublicWidgetZones.OrderSummaryContentBefore,
            PublicWidgetZones.OrderSummaryCartFooter,
            PublicWidgetZones.OrderSummaryContentDeals,
            PublicWidgetZones.OrderSummaryContentAfter,
            PublicWidgetZones.ProductDetailsBottom
        });
    }

    public bool HideInWidgetList => false;

    public override string GetConfigurationPageUrl()
        => $"{_webHelper.GetStoreLocation()}Admin/ThreePlusOne/Configure";

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new ThreePlusOneSettings
        {
            IsEnabled = false,
            CategoryIds = string.Empty,
            IncludeSubCategories = true,
            BuyQuantity = 3,
            FreeQuantity = 1,
            MaxFreeItemsPerOrder = 0,
            RankingPriceMode = RankingPriceMode.WithoutCouponDiscounts,
            CreditMode = CreditMode.BasePrice,
            ShowWidgetInCart = true,
            CartWidgetZone = PublicWidgetZones.OrderSummaryContentBefore,
            PulseWhenEligible = true,
            RewriteShippingRow = true,
            FreeShippingLabel = "Zdarma",
            FreeShippingThreshold = decimal.Zero,
            ShippingRowSelector = ".shipping-cost .cart-total-right",
            PlacementSelector = ".fsp-widget",
            PlacementMode = "before",
            ShowWidgetOnProductPage = true,
            SubTotalDiscountLabel = "Sleva 3+1",
            EmitDiagnostics = true,
            AccentColor = ThreePlusOneDefaults.DefaultAccentColor,
            InkColor = ThreePlusOneDefaults.DefaultInkColor
        });

        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Misc.ThreePlusOne.Cart.Title"] = "Akce {0}+{1} zdarma",
            ["Plugins.Misc.ThreePlusOne.Cart.Progress"] = "Přidejte ještě {0} ks a nejlevnější kus dostanete zdarma.",
            ["Plugins.Misc.ThreePlusOne.Cart.Applied"] = "Nejlevnější kus máte zdarma, sleva {0}.",
            ["Plugins.Misc.ThreePlusOne.Product.Eligible"] = "Tento produkt je zapojen do akce {0}+{1} zdarma."
        });

        //přejmenování jádrového řádku slevy v souhrnu košíku a na objednávce
        await _localizationService.AddOrUpdateLocaleResourceAsync(ThreePlusOneDefaults.CartDiscountLabelResource, "Sleva 3+1");
        await _localizationService.AddOrUpdateLocaleResourceAsync(ThreePlusOneDefaults.OrderDiscountLabelResource, "Sleva 3+1");

        //widget se musí zaregistrovat mezi aktivní, jinak se boxy v košíku ani na produktu nevykreslí
        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(ThreePlusOneDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(ThreePlusOneDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await base.InstallAsync();
    }

    /// <summary>
    /// Volá se při nahrání novější verze pluginu – dotáhne nastavení, které starší
    /// instalace ještě neznala, ať nemusí uživatel nic překlikávat ručně.
    /// </summary>
    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        var settings = await _settingService.LoadSettingAsync<ThreePlusOneSettings>();
        var changed = false;

        //původní obecná zelená → firemní zelená
        if (string.IsNullOrWhiteSpace(settings.AccentColor) ||
            settings.AccentColor.Equals("#22c55e", StringComparison.OrdinalIgnoreCase))
        {
            settings.AccentColor = ThreePlusOneDefaults.DefaultAccentColor;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(settings.InkColor))
        {
            settings.InkColor = ThreePlusOneDefaults.DefaultInkColor;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(settings.FreeShippingLabel))
        {
            settings.FreeShippingLabel = "Zdarma";
            settings.RewriteShippingRow = true;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(settings.ShippingRowSelector))
        {
            settings.ShippingRowSelector = ".shipping-cost .cart-total-right";
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(settings.SubTotalDiscountLabel))
        {
            settings.SubTotalDiscountLabel = "Sleva 3+1";
            changed = true;
        }

        if (changed)
        {
            await _settingService.SaveSettingAsync(settings);
            await _settingService.ClearCacheAsync();
        }

        //widget musí zůstat mezi aktivními, jinak se blok nevykreslí
        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(ThreePlusOneDefaults.SystemName, StringComparer.InvariantCultureIgnoreCase))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(ThreePlusOneDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await _localizationService.AddOrUpdateLocaleResourceAsync(ThreePlusOneDefaults.CartDiscountLabelResource, settings.SubTotalDiscountLabel, ThreePlusOneDefaults.LabelLanguageCulture);
        await _localizationService.AddOrUpdateLocaleResourceAsync(ThreePlusOneDefaults.OrderDiscountLabelResource, settings.SubTotalDiscountLabel, ThreePlusOneDefaults.LabelLanguageCulture);

        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(ThreePlusOneDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Remove(ThreePlusOneDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await _settingService.DeleteSettingAsync<ThreePlusOneSettings>();
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Misc.ThreePlusOne");

        //vrátit jádrový popisek slevy
        await _localizationService.AddOrUpdateLocaleResourceAsync(ThreePlusOneDefaults.CartDiscountLabelResource, ThreePlusOneDefaults.DefaultDiscountLabel);
        await _localizationService.AddOrUpdateLocaleResourceAsync(ThreePlusOneDefaults.OrderDiscountLabelResource, ThreePlusOneDefaults.DefaultDiscountLabel);
        await base.UninstallAsync();
    }
}
