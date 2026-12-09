using Nop.Core;
using Nop.Plugin.Misc.FreeShippingProgress.Components;
using Nop.Plugin.Misc.FreeShippingProgress.Infrastructure;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Misc.FreeShippingProgress;

public class FreeShippingProgressPlugin : BasePlugin, IWidgetPlugin
{
    private readonly ISettingService _settingService;
    private readonly ILocalizationService _localizationService;
    private readonly ILanguageService _languageService;
    private readonly IWebHelper _webHelper;

    public FreeShippingProgressPlugin(
        ISettingService settingService,
        ILocalizationService localizationService,
        ILanguageService languageService,
        IWebHelper webHelper)
    {
        _settingService = settingService;
        _localizationService = localizationService;
        _languageService = languageService;
        _webHelper = webHelper;
    }

    // nopCommerce 4.80 i 4.90: vrací Type, ne string!
    public Type GetWidgetViewComponent(string widgetZone)
        => typeof(FreeShippingProgressViewComponent);

    // Vždy vrátit všechny zóny – viditelnost řeší ViewComponent
    public Task<IList<string>> GetWidgetZonesAsync()
    {
        return Task.FromResult<IList<string>>(new List<string>
        {
            PublicWidgetZones.OrderSummaryContentBefore,  // Košík
            PublicWidgetZones.HeaderLinksAfter,           // Header (místo neexistujícího FlyoutShoppingCartSummary)
            PublicWidgetZones.ProductDetailsBottom,       // Produktová stránka
        });
    }

    public bool HideInWidgetList => false;

    public override string GetConfigurationPageUrl()
        => $"{_webHelper.GetStoreLocation()}Admin/FreeShippingProgress/Configure";

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new FreeShippingProgressSettings
        {
            IsEnabled         = true,
            //2.1.1: výchozí prahy jako pravidla s měnou, starý ThresholdsJson bral částky v hlavní měně
            //(Slovensko pak mělo dopravu zdarma od 59 Kč místo 59 €)
            ThresholdsJson    = "{\"CZ\":1490}",
            ThresholdRulesJson = "[{\"Country\":\"CZ\",\"Currency\":\"CZK\",\"Amount\":1490},{\"Country\":\"SK\",\"Currency\":\"EUR\",\"Amount\":59},{\"Country\":\"DE\",\"Currency\":\"EUR\",\"Amount\":79},{\"Country\":\"PL\",\"Currency\":\"PLN\",\"Amount\":199},{\"Country\":\"AT\",\"Currency\":\"EUR\",\"Amount\":69}]",
            DefaultThreshold  = 1490m,
            ShowInCart        = true,
            ShowInFlyoutCart  = true,
            ShowOnProductPage = false,
            AnimateOnLoad     = true,
            ProgressColor     = "#22c55e",
            SuccessColor      = "#16a34a",
        });

        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Misc.FreeShippingProgress.Fields.ThresholdsJson"]    = "Prahy podle zemí (JSON)",
            ["Plugins.Misc.FreeShippingProgress.Fields.DefaultThreshold"]  = "Výchozí práh",
            ["Plugins.Misc.FreeShippingProgress.Fields.ShowInCart"]        = "Zobrazit v košíku",
            ["Plugins.Misc.FreeShippingProgress.Fields.ShowInFlyoutCart"]  = "Zobrazit v mini-košíku",
            ["Plugins.Misc.FreeShippingProgress.Fields.ShowOnProductPage"] = "Zobrazit na produktové stránce",
            ["Plugins.Misc.FreeShippingProgress.Fields.AnimateOnLoad"]     = "Animace při načtení",
            ["Plugins.Misc.FreeShippingProgress.Fields.ProgressColor"]     = "Barva progress baru",
            ["Plugins.Misc.FreeShippingProgress.Fields.SuccessColor"]      = "Barva při splnění",
            ["Plugins.Misc.FreeShippingProgress.Texts.Title"]              = "Texty ukazatele",
            ["Plugins.Misc.FreeShippingProgress.Texts.Saved"]              = "Texty byly uloženy.",
            ["Plugins.Misc.FreeShippingProgress.Texts.Reset"]              = "Texty byly obnoveny na výchozí překlady.",
        });

        await EnsurePublicTextsAsync(overwrite: true);

        await base.InstallAsync();
    }

    /// <summary>
    /// Volá nopCommerce po nahrání novější verze — doplní texty, aby po aktualizaci
    /// nebylo nutné plugin odinstalovat a nainstalovat znovu.
    /// </summary>
    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await EnsurePublicTextsAsync(overwrite: false);
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    /// <summary>
    /// Rozepíše texty ukazatele do všech jazyků obchodu.
    /// <paramref name="overwrite"/> false doplní jen to, co chybí, a ručně upravené texty nechá být;
    /// true je přepíše výchozími překlady (obnovení z nastavení pluginu).
    /// Jazyk bez připraveného překladu dostane angličtinu.
    /// </summary>
    public async Task EnsurePublicTextsAsync(bool overwrite)
    {
        foreach (var language in await _languageService.GetAllLanguagesAsync(showHidden: true))
        {
            var code = WidgetTexts.TwoLetterCode(language.LanguageCulture, language.UniqueSeoCode);
            var texts = WidgetTexts.For(code);
            var toSave = new Dictionary<string, string>();

            foreach (var pair in texts)
            {
                if (!overwrite)
                {
                    var existing = await _localizationService.GetResourceAsync(
                        pair.Key, language.Id, logIfNotFound: false, defaultValue: string.Empty);
                    if (!string.IsNullOrEmpty(existing)) continue;
                }
                toSave[pair.Key] = pair.Value;
            }

            if (toSave.Count > 0)
                await _localizationService.AddOrUpdateLocaleResourceAsync(toSave, language.Id);
        }
    }

    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<FreeShippingProgressSettings>();
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Misc.FreeShippingProgress");
        await base.UninstallAsync();
    }
}
