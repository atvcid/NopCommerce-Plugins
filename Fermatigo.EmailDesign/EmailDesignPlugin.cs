using Fermatigo.EmailDesign.Services;
using Nop.Core.Infrastructure;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Plugins;

namespace Fermatigo.EmailDesign;

/// <summary>
/// Vzhled e-mailů Fermatigo World: šablony pro zákazníky ve všech jazycích a tabulka položek v barvách e-shopu.
/// Instalace a aktualizace zapíšou šablony, odinstalace vrátí původní.
/// </summary>
public class EmailDesignPlugin : BasePlugin
{
    private readonly EmailTemplateInstaller _installer;

    //instalátor se skládá tady, ne přes DI: registrace pluginu (PluginNopStartup) ještě při instalaci nemusí platit
    public EmailDesignPlugin(ILanguageService languageService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        ILogger logger,
        IMessageTemplateService messageTemplateService,
        INopFileProvider fileProvider,
        ISettingService settingService)
    {
        _installer = new EmailTemplateInstaller(languageService, localizationService, localizedEntityService, logger,
            messageTemplateService, fileProvider, settingService);
    }

    public override async Task InstallAsync()
    {
        await _installer.PouzijAsync();
        await _installer.NastavTextyAsync();
        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await _installer.PouzijAsync();
        await _installer.NastavTextyAsync();
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        await _installer.ObnovAsync();
        await base.UninstallAsync();
    }
}
