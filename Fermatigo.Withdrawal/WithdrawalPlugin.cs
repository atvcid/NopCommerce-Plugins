using Fermatigo.Withdrawal.Components;
using Fermatigo.Withdrawal.Infrastructure;
using Nop.Core;
using Nop.Core.Domain.Cms;
using Nop.Services.Cms;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;

namespace Fermatigo.Withdrawal;

/// <summary>
/// Odstoupení od smlouvy (stránka /odstoupeni-od-smlouvy) a od 2.1.0 i storno nezaplacené objednávky
/// zákazníkem: widget na konci stránky přidá tlačítko Stornovat do Moje objednávky.
/// </summary>
public class WithdrawalPlugin : BasePlugin, IMiscPlugin, IWidgetPlugin
{
    private readonly ISettingService _settingService;
    private readonly ILocalizationService _localizationService;
    private readonly ILanguageService _languageService;
    private readonly IWebHelper _webHelper;
    private readonly WidgetSettings _widgetSettings;

    public WithdrawalPlugin(
        ISettingService settingService,
        ILocalizationService localizationService,
        ILanguageService languageService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings)
    {
        _settingService = settingService;
        _localizationService = localizationService;
        _languageService = languageService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
    }

    public bool HideInWidgetList => false;

    public Task<IList<string>> GetWidgetZonesAsync()
        => Task.FromResult<IList<string>>(new List<string> { PublicWidgetZones.BodyEndHtmlTagBefore });

    public Type GetWidgetViewComponent(string widgetZone) => typeof(OrderCancelViewComponent);

    /// <summary>Widget storna se zapne sám (Konfigurace → Widgety), vypnout jde i v nastavení pluginu.</summary>
    private async Task ActivateWidgetAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(PluginDescriptor.SystemName))
            return;
        _widgetSettings.ActiveWidgetSystemNames.Add(PluginDescriptor.SystemName);
        await _settingService.SaveSettingAsync(_widgetSettings);
    }

    public override string GetConfigurationPageUrl()
        => $"{_webHelper.GetStoreLocation()}Admin/FmWithdrawal/Configure";

    /// <summary>
    /// Veřejné texty do všech jazyků obchodu (jazyk bez překladu dostane angličtinu)
    /// a popisky administrace česky. Při aktualizaci pluginu se texty přepíšou výchozími.
    /// </summary>
    private async Task AddResourcesAsync()
    {
        foreach (var language in await _languageService.GetAllLanguagesAsync(showHidden: true))
        {
            var texts = WithdrawalTexts.For(language.UniqueSeoCode)
                .ToDictionary(x => WithdrawalDefaults.ResourcePrefix + x.Key, x => x.Value);
            await _localizationService.AddOrUpdateLocaleResourceAsync(texts, language.Id);
        }

        // text z 1.1.0 nahradil ReturnNote
        await _localizationService.DeleteLocaleResourceAsync(WithdrawalDefaults.ResourcePrefix + "B2BNote");

        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            [WithdrawalDefaults.ResourcePrefix + "Admin.Enabled"] = "Zapnuto",
            [WithdrawalDefaults.ResourcePrefix + "Admin.Enabled.Hint"] = "Vypnutím zmizí tlačítko v patičce a stránka s formulářem vrátí chybu 404.",
            [WithdrawalDefaults.ResourcePrefix + "Admin.CancelEnabled"] = "Storno nezaplacené objednávky",
            [WithdrawalDefaults.ResourcePrefix + "Admin.CancelEnabled.Hint"] = "Zákazník si v Moje objednávky sám stornuje nezaplacenou objednávku (stejně jako Zrušit objednávku v administraci). E-shopu přijde e-mail na adresu níže.",
            [WithdrawalDefaults.ResourcePrefix + "Admin.RecipientEmail"] = "E-mail pro odstoupení a storno",
            [WithdrawalDefaults.ResourcePrefix + "Admin.RecipientEmail.Hint"] = "Kam se posílají odstoupení od smlouvy a e-maily o stornu objednávky zákazníkem. Prázdné pole = adresa výchozího e-mailového účtu obchodu.",
            [WithdrawalDefaults.ResourcePrefix + "Admin.ComplaintUrl"] = "Odkaz pro reklamace",
            [WithdrawalDefaults.ResourcePrefix + "Admin.ComplaintUrl.Hint"] = "Kam vede odkaz „Jak reklamovat“ na stránce odstoupení. Prázdné pole = stránka Doprava a vrácení (/shipping-returns).",
            [WithdrawalDefaults.ResourcePrefix + "Admin.WithdrawalDays"] = "Lhůta pro odstoupení (dny)",
            [WithdrawalDefaults.ResourcePrefix + "Admin.WithdrawalDays.Hint"] = "Jen pro text na stránce. Zákonná lhůta je 14 dní."
        });
    }

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new WithdrawalSettings
        {
            Enabled = true,
            CancelEnabled = true,
            RecipientEmail = string.Empty,
            ComplaintUrl = string.Empty,
            WithdrawalDays = 14
        });
        await AddResourcesAsync();
        await ActivateWidgetAsync();
        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await AddResourcesAsync();
        // storno přibylo ve 2.1.0: při aktualizaci ze starší verze zapnout widget
        if (Version.TryParse(currentVersion, out var v) && v < new Version(2, 1, 0))
            await ActivateWidgetAsync();
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Remove(PluginDescriptor.SystemName))
            await _settingService.SaveSettingAsync(_widgetSettings);
        await _settingService.DeleteSettingAsync<WithdrawalSettings>();
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Fermatigo.Withdrawal");
        await base.UninstallAsync();
    }
}
