using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Directory;
using Nop.Plugin.Misc.FreeShippingProgress.Services;
using Nop.Services.Directory;
using Nop.Plugin.Misc.FreeShippingProgress.Infrastructure;
using Nop.Plugin.Misc.FreeShippingProgress.Models;
using Nop.Services.Localization;
using Nop.Services.Configuration;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.FreeShippingProgress.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class FreeShippingProgressController : BasePluginController
{
    private readonly ISettingService _settingService;
    private readonly IPermissionService _permissionService;
    private readonly INotificationService _notificationService;
    private readonly IStoreContext _storeContext;
    private readonly ILocalizationService _localizationService;
    private readonly ILanguageService _languageService;
    private readonly FreeShippingProgressPlugin _plugin;
    private readonly ICountryService _countryService;
    private readonly ICurrencyService _currencyService;
    private readonly CurrencySettings _currencySettings;

    public FreeShippingProgressController(
        ISettingService settingService,
        IPermissionService permissionService,
        INotificationService notificationService,
        IStoreContext storeContext,
        ILocalizationService localizationService,
        ILanguageService languageService,
        FreeShippingProgressPlugin plugin,
        ICountryService countryService,
        ICurrencyService currencyService,
        CurrencySettings currencySettings)
    {
        _settingService = settingService;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _storeContext = storeContext;
        _localizationService = localizationService;
        _languageService = languageService;
        _plugin = plugin;
        _countryService = countryService;
        _currencyService = currencyService;
        _currencySettings = currencySettings;
    }

    public async Task<IActionResult> Configure()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var storeId  = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<FreeShippingProgressSettings>(storeId);

        var model = new ConfigureModel
        {
            IsEnabled         = settings.IsEnabled,
            ThresholdsJson    = settings.ThresholdsJson,
            DefaultThreshold  = settings.DefaultThreshold,
            ThresholdRulesJson  = System.Text.Json.JsonSerializer.Serialize(
                FreeShippingRule.Parse(settings.ThresholdRulesJson, settings.ThresholdsJson)),
            DefaultCurrencyCode = settings.DefaultCurrencyCode,
            ShowInCart        = settings.ShowInCart,
            ShowInFlyoutCart  = settings.ShowInFlyoutCart,
            ShowOnProductPage = settings.ShowOnProductPage,
            AnimateOnLoad     = settings.AnimateOnLoad,
            ProgressColor     = settings.ProgressColor,
            SuccessColor      = settings.SuccessColor,
            LanguageTexts     = await BuildLanguageTextsAsync(),
        };

        var primary = await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId);
        model.PrimaryCurrencyCode = primary?.CurrencyCode ?? string.Empty;
        model.AvailableCurrencies = (await _currencyService.GetAllCurrenciesAsync(showHidden: true))
            .OrderByDescending(c => c.Id == _currencySettings.PrimaryStoreCurrencyId)
            .ThenBy(c => c.DisplayOrder)
            .Select(c => c.CurrencyCode.ToUpperInvariant())
            .Distinct()
            .ToList();
        model.AvailableCountries = (await _countryService.GetAllCountriesAsync(showHidden: true))
            .Where(c => !string.IsNullOrWhiteSpace(c.TwoLetterIsoCode))
            .OrderBy(c => c.Name)
            .Select(c => new KeyValuePair<string, string>(c.TwoLetterIsoCode.ToUpperInvariant(), c.Name))
            .ToList();

        return View("~/Plugins/Misc.FreeShippingProgress/Views/FreeShippingProgress/Configure.cshtml", model);
    }

    /// <summary>
    /// Jediná POST akce pro celý formulář; tlačítka rozlišuje podle odeslaného pole.
    /// Vědomě bez FormValueRequired — tlačítko bez atributu value odesílá prázdnou hodnotu,
    /// kterou ten atribut nepovažuje za splněnou, a akce by se pak vůbec nenašla.
    /// </summary>
    [HttpPost, ActionName("Configure")]
    public async Task<IActionResult> ConfigurePost(ConfigureModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        if (Request.Form.ContainsKey("resettexts"))
        {
            await _plugin.EnsurePublicTextsAsync(overwrite: true);
            _notificationService.SuccessNotification(
                await _localizationService.GetResourceAsync("Plugins.Misc.FreeShippingProgress.Texts.Reset"));
            return await Configure();
        }

        await SaveLanguageTextsAsync(model.LanguageTexts);

        var storeId  = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<FreeShippingProgressSettings>(storeId);

        settings.IsEnabled        = model.IsEnabled;
        settings.ThresholdsJson   = model.ThresholdsJson;
        settings.DefaultThreshold = model.DefaultThreshold;
        // pravidla: jedna země = jeden řádek (poslední vyhrává), měna velkými písmeny
        var rules = FreeShippingRule.Parse(model.ThresholdRulesJson, null)
            .GroupBy(r => r.Country).Select(g => g.Last()).ToList();
        settings.ThresholdRulesJson  = System.Text.Json.JsonSerializer.Serialize(rules);
        settings.DefaultCurrencyCode = (model.DefaultCurrencyCode ?? string.Empty).Trim().ToUpperInvariant();
        settings.ShowInCart        = model.ShowInCart;
        settings.ShowInFlyoutCart  = model.ShowInFlyoutCart;
        settings.ShowOnProductPage = model.ShowOnProductPage;
        settings.AnimateOnLoad     = model.AnimateOnLoad;
        settings.ProgressColor     = model.ProgressColor;
        settings.SuccessColor      = model.SuccessColor;

        await _settingService.SaveSettingAsync(settings, storeId);
        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification("Nastavení bylo uloženo.");

        return await Configure();
    }

    /// <summary>Načte texty pro každý jazyk obchodu, ať je lze upravit přímo v nastavení.</summary>
    private async Task<List<LanguageTextsModel>> BuildLanguageTextsAsync()
    {
        var rows = new List<LanguageTextsModel>();
        foreach (var language in await _languageService.GetAllLanguagesAsync(showHidden: true))
        {
            rows.Add(new LanguageTextsModel
            {
                LanguageId   = language.Id,
                LanguageName = language.Name,
                Achieved  = await _localizationService.GetResourceAsync(
                    WidgetTexts.Achieved, language.Id, logIfNotFound: false, defaultValue: string.Empty),
                Remaining = await _localizationService.GetResourceAsync(
                    WidgetTexts.Remaining, language.Id, logIfNotFound: false, defaultValue: string.Empty)
            });
        }
        return rows;
    }

    /// <summary>Uloží upravené texty. Prázdné pole se přeskočí, ať se omylem nesmaže hláška.</summary>
    private async Task SaveLanguageTextsAsync(List<LanguageTextsModel>? rows)
    {
        foreach (var row in rows ?? new List<LanguageTextsModel>())
        {
            var toSave = new Dictionary<string, string>();
            if (!string.IsNullOrWhiteSpace(row.Achieved))  toSave[WidgetTexts.Achieved]  = row.Achieved.Trim();
            if (!string.IsNullOrWhiteSpace(row.Remaining)) toSave[WidgetTexts.Remaining] = row.Remaining.Trim();
            if (toSave.Count > 0)
                await _localizationService.AddOrUpdateLocaleResourceAsync(toSave, row.LanguageId);
        }
    }
}
