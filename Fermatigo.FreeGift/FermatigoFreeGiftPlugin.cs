using Fermatigo.FreeGift.Services;
using Nop.Core;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;

namespace Fermatigo.FreeGift;

public class FermatigoFreeGiftPlugin : BasePlugin, IMiscPlugin
{
    private readonly ISettingService _settingService;
    private readonly ILocalizationService _localizationService;
    private readonly GiftLocalizationService _giftLocalization;
    private readonly IWebHelper _webHelper;

    public FermatigoFreeGiftPlugin(
        ISettingService settingService,
        ILocalizationService localizationService,
        GiftLocalizationService giftLocalization,
        IWebHelper webHelper)
    {
        _settingService = settingService;
        _localizationService = localizationService;
        _giftLocalization = giftLocalization;
        _webHelper = webHelper;
    }

    public override string GetConfigurationPageUrl()
        => $"{_webHelper.GetStoreLocation()}Admin/FmFreeGift/Configure";

    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new FermatigoFreeGiftSettings
        {
            Enabled = true,
            TiersJson = "[{\"Threshold\":1500,\"ProductId\":0,\"Label\":\"Kosmetický vzorek\"},{\"Threshold\":3000,\"ProductId\":0,\"Label\":\"Fermatigo lžička\"},{\"Threshold\":5000,\"ProductId\":0,\"Label\":\"Fermatigo balíček\"}]",
            TiersJsonByLanguage = "{}",
            AutoAddToCart = false
        });

        await _giftLocalization.AddOrUpdateAdminResourcesAsync();
        await _giftLocalization.SyncPublicTextsAsync();

        await base.InstallAsync();
    }

    /// <summary>
    /// Volá nopCommerce po nahrání novější verze. Doplní popisky administrace i chybějící texty
    /// banneru, aby po aktualizaci nebylo nutné plugin odinstalovat a nainstalovat znovu.
    /// </summary>
    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await _giftLocalization.AddOrUpdateAdminResourcesAsync();
        await _giftLocalization.EnsurePublicTextsAsync();
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    public override async Task UninstallAsync()
    {
        await _settingService.DeleteSettingAsync<FermatigoFreeGiftSettings>();
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Fermatigo.FreeGift");
        await base.UninstallAsync();
    }
}
