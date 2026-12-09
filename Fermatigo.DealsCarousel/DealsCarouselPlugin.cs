using Fermatigo.DealsCarousel.Components;
using Nop.Core;
using Nop.Core.Domain.Cms;
using Nop.Services.Catalog;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;

namespace Fermatigo.DealsCarousel;

public class DealsCarouselPlugin : BasePlugin, IWidgetPlugin
{
    private const string ResourcePrefix = "Plugins.Fermatigo.DealsCarousel";

    private readonly ISettingService _settingService;
    private readonly ILocalizationService _localizationService;
    private readonly ICategoryService _categoryService;
    private readonly IWebHelper _webHelper;
    private readonly WidgetSettings _widgetSettings;

    public DealsCarouselPlugin(
        ISettingService settingService,
        ILocalizationService localizationService,
        ICategoryService categoryService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings)
    {
        _settingService = settingService;
        _localizationService = localizationService;
        _categoryService = categoryService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
    }

    public bool HideInWidgetList => false;

    public override string GetConfigurationPageUrl()
        => $"{_webHelper.GetStoreLocation()}Admin/FmDeals/Configure";

    public async Task<IList<string>> GetWidgetZonesAsync()
    {
        var settings = await _settingService.LoadSettingAsync<DealsCarouselSettings>();
        return new List<string> { settings.WidgetZone };
    }

    public Type GetWidgetViewComponent(string widgetZone) => typeof(DealsCarouselViewComponent);

    private Task AddResourcesAsync()
        => _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            [ResourcePrefix + ".Enabled"] = "Zapnuto",
            [ResourcePrefix + ".Enabled.Hint"] = "Vypnutý blok se na úvodní stránce nezobrazí.",
            [ResourcePrefix + ".Title"] = "Nadpis",
            [ResourcePrefix + ".Title.Hint"] = "Nadpis bloku na úvodní stránce.",
            [ResourcePrefix + ".CategoryId"] = "Kategorie",
            [ResourcePrefix + ".CategoryId.Hint"] = "Z této kategorie se berou produkty, v pořadí nastaveném v kategorii.",
            [ResourcePrefix + ".MaxProducts"] = "Počet produktů",
            [ResourcePrefix + ".MaxProducts.Hint"] = "Kolik produktů se v bloku zobrazí, nejvýše 48.",
            [ResourcePrefix + ".Layout"] = "Vzhled",
            [ResourcePrefix + ".Layout.Hint"] = "Bento: první produkt ve velké dlaždici, ostatní v menších, poslední dlaždice vede do kategorie (potřebuje aspoň 5 produktů, jinak 3D karusel). 3D karusel se sám pomalu otáčí, při najetí myší se zastaví (při méně než 3 produktech řádek karet).",
            [ResourcePrefix + ".WidgetZone"] = "Umístění",
            [ResourcePrefix + ".WidgetZone.Hint"] = "Kde na úvodní stránce se blok zobrazí.",
            [ResourcePrefix + ".ShowPv"] = "Zobrazovat hodnotu PV bodů",
            [ResourcePrefix + ".ShowPv.Hint"] = "Zapnuto: karty v bloku ukazují hodnotu PV bodů i s popiskem („Hodnota PV bodů: 22 PV“). Vypnuto: řádek s PV body se v kartách bloku nezobrazí, jinde na webu zůstává."
        });

    public override async Task InstallAsync()
    {
        var category = (await _categoryService.GetAllCategoriesAsync(showHidden: true))
            .FirstOrDefault(c => string.Equals(c.Name, DealsCarouselDefaults.DefaultCategoryName, StringComparison.Ordinal));

        await _settingService.SaveSettingAsync(new DealsCarouselSettings
        {
            Enabled = true,
            Title = DealsCarouselDefaults.Title,
            CategoryId = category?.Id ?? 0,
            MaxProducts = 12,
            WidgetZone = DealsCarouselDefaults.WidgetZone,
            Layout = DealsCarouselDefaults.LayoutBento
        });

        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(PluginDescriptor.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(PluginDescriptor.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await AddResourcesAsync();
        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await AddResourcesAsync();

        /* Od 2.0.0 (pre-production) bez převodu vzhledu z dávné verze 1.1.0 na Bento:
           nikde nainstalovaná není a převod by přepsal vzhled zvolený v administraci. */
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Remove(PluginDescriptor.SystemName))
            await _settingService.SaveSettingAsync(_widgetSettings);

        await _settingService.DeleteSettingAsync<DealsCarouselSettings>();
        await _localizationService.DeleteLocaleResourcesAsync(ResourcePrefix);
        await base.UninstallAsync();
    }
}
