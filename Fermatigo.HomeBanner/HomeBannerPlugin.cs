using Fermatigo.HomeBanner.Components;
using Fermatigo.HomeBanner.Domain;
using Newtonsoft.Json;
using Nop.Core;
using Nop.Core.Domain.Cms;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Plugins;

namespace Fermatigo.HomeBanner;

public class HomeBannerPlugin : BasePlugin, IWidgetPlugin
{
    private const string P = HomeBannerDefaults.ResourcePrefix;

    private readonly ISettingService _settingService;
    private readonly ILocalizationService _localizationService;
    private readonly IPictureService _pictureService;
    private readonly IWebHelper _webHelper;
    private readonly WidgetSettings _widgetSettings;

    public HomeBannerPlugin(
        ISettingService settingService,
        ILocalizationService localizationService,
        IPictureService pictureService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings)
    {
        _settingService = settingService;
        _localizationService = localizationService;
        _pictureService = pictureService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
    }

    public bool HideInWidgetList => false;

    public override string GetConfigurationPageUrl()
        => $"{_webHelper.GetStoreLocation()}Admin/FmHomeBanner/Configure";

    public async Task<IList<string>> GetWidgetZonesAsync()
    {
        var settings = await _settingService.LoadSettingAsync<HomeBannerSettings>();
        return new List<string> { string.IsNullOrEmpty(settings.WidgetZone) ? HomeBannerDefaults.WidgetZone : settings.WidgetZone };
    }

    public Type GetWidgetViewComponent(string widgetZone) => typeof(HomeBannerViewComponent);

    private Task AddResourcesAsync()
        => _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            [P + ".Enabled"] = "Zapnuto",
            [P + ".Enabled.Hint"] = "Vypnutý banner se na webu nezobrazí, nastavení i obrázky zůstanou.",
            [P + ".IntervalMs"] = "Doba zobrazení (ms)",
            [P + ".IntervalMs.Hint"] = "Jak dlouho je jeden banner vidět, než se posune na další. 6000 = 6 sekund.",
            [P + ".TransitionMs"] = "Délka posunu (ms)",
            [P + ".TransitionMs.Hint"] = "Jak dlouho trvá animace posunu na další banner. 800 = 0,8 sekundy.",
            [P + ".AccentColor"] = "Barva ukazatele",
            [P + ".AccentColor.Hint"] = "Barva ukazatele průběhu a popisku aktuálního banneru.",
            [P + ".MobileBreakpoint"] = "Šířka pro mobil (px)",
            [P + ".MobileBreakpoint.Hint"] = "Do této šířky okna se použije obrázek pro mobil a bannery „Jen mobil“.",
            [P + ".PauseOnHover"] = "Zastavit při najetí myší",
            [P + ".PauseOnHover.Hint"] = "Když je nad bannerem myš, další banner nepřijde.",
            [P + ".ShowLabels"] = "Zobrazovat popisky",
            [P + ".ShowLabels.Hint"] = "Nad ukazatelem průběhu se ukazují popisky bannerů. Na mobilu se popisky schovají vždy.",
            [P + ".WidgetZone"] = "Umístění",
            [P + ".WidgetZone.Hint"] = "Kde na úvodní stránce se banner zobrazí.",
            [P + ".PictureId"] = "Obrázek pro počítač",
            [P + ".PictureId.Hint"] = "Hlavní obrázek banneru (JPG, PNG nebo WebP), například 1980 × 459 px.",
            [P + ".MobilePictureId"] = "Obrázek pro mobil",
            [P + ".MobilePictureId.Hint"] = "Nepovinné. Na mobilu se místo hlavního obrázku zobrazí tento, může mít jiný rozměr.",
            [P + ".Title"] = "Popisek",
            [P + ".Title.Hint"] = "Krátký text nad ukazatelem průběhu. Když je prázdný, použije se alternativní text.",
            [P + ".AltText"] = "Alternativní text",
            [P + ".AltText.Hint"] = "Popis obrázku pro vyhledávače a čtečky obrazovky.",
            [P + ".LinkUrl"] = "Odkaz",
            [P + ".LinkUrl.Hint"] = "Kam banner po kliknutí vede. Prázdné = banner není odkaz.",
            [P + ".OpenInNewWindow"] = "Otevřít v novém okně",
            [P + ".OpenInNewWindow.Hint"] = "Odkaz se otevře v nové záložce.",
            [P + ".Device"] = "Zobrazit na",
            [P + ".Device.Hint"] = "Všude, jen na počítači a tabletu, nebo jen na mobilu.",
            [P + ".LanguageId"] = "Jazyk",
            [P + ".LanguageId.Hint"] = "Banner se zobrazí jen v tomto jazyce webu. Všechny jazyky = vždy.",
            [P + ".Published"] = "Zveřejněno",
            [P + ".Published.Hint"] = "Nezveřejněný banner zůstane uložený, ale na webu se nezobrazí.",
            [P + ".Previous"] = "Předchozí banner",
            [P + ".Next"] = "Další banner",
            [P + ".Region"] = "Bannery"
        });

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new HomeBannerSettings());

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
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        // obrázky bannerů smazat, jinak by v databázi zůstaly bez použití
        var settings = await _settingService.LoadSettingAsync<HomeBannerSettings>();
        var slides = string.IsNullOrEmpty(settings.Slides)
            ? new List<BannerSlide>()
            : JsonConvert.DeserializeObject<List<BannerSlide>>(settings.Slides) ?? new List<BannerSlide>();
        foreach (var id in slides.SelectMany(s => new[] { s.PictureId, s.MobilePictureId }).Where(id => id > 0).Distinct())
            if (await _pictureService.GetPictureByIdAsync(id) is { } picture)
                await _pictureService.DeletePictureAsync(picture);

        if (_widgetSettings.ActiveWidgetSystemNames.Remove(PluginDescriptor.SystemName))
            await _settingService.SaveSettingAsync(_widgetSettings);

        await _settingService.DeleteSettingAsync<HomeBannerSettings>();
        await _localizationService.DeleteLocaleResourcesAsync(P);
        await base.UninstallAsync();
    }
}
