using System.Text.Json;
using Fermatigo.FreeGift.Domain;
using Fermatigo.FreeGift.Models;
using Fermatigo.FreeGift.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Fermatigo.FreeGift.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class FmFreeGiftController : BasePluginController
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private static readonly JsonSerializerOptions JsonWriteOpts = new() { WriteIndented = false };

    private readonly FermatigoFreeGiftSettings _settings;
    private readonly ISettingService _settingService;
    private readonly IPermissionService _permissionService;
    private readonly INotificationService _notificationService;
    private readonly ILocalizationService _localizationService;
    private readonly ILanguageService _languageService;
    private readonly GiftLocalizationService _giftLocalization;

    public FmFreeGiftController(
        FermatigoFreeGiftSettings settings,
        ISettingService settingService,
        IPermissionService permissionService,
        INotificationService notificationService,
        ILocalizationService localizationService,
        ILanguageService languageService,
        GiftLocalizationService giftLocalization)
    {
        _settings = settings;
        _settingService = settingService;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _localizationService = localizationService;
        _languageService = languageService;
        _giftLocalization = giftLocalization;
    }

    public async Task<IActionResult> Configure()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        // Popisky obnovujeme při každém otevření — změny textů se pak projeví bez přeinstalace.
        await _giftLocalization.AddOrUpdateAdminResourcesAsync();
        // Pojistka po aktualizaci: doplní jen texty, které v některém jazyce chybí.
        await _giftLocalization.EnsurePublicTextsAsync();

        var model = new ConfigurationModel
        {
            Enabled = _settings.Enabled,
            TiersJson = _settings.TiersJson,
            AutoAddToCart = _settings.AutoAddToCart,
            GiftPrice = _settings.GiftPrice,
            PrimaryCurrencyCode = await PrimaryCurrencyCodeAsync(),
            LanguageTiers = await BuildLanguageTiersAsync()
        };
        return View("~/Plugins/Fermatigo.FreeGift/Views/Admin/Configure.cshtml", model);
    }

    /// <summary>
    /// Jediná POST akce pro celý formulář. Obě tlačítka rozlišujeme podle odeslaného pole,
    /// ne přes FormValueRequired: tlačítko bez atributu value odešle prázdnou hodnotu,
    /// kterou ten atribut nepovažuje za splněnou, a akce by se pak vůbec nenašla.
    /// </summary>
    [HttpPost, ActionName("Configure")]
    public async Task<IActionResult> ConfigurePost(ConfigurationModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        if (Request.Form.ContainsKey("synctexts"))
        {
            await _giftLocalization.SyncPublicTextsAsync();
            _notificationService.SuccessNotification(
                await _localizationService.GetResourceAsync("Plugins.Fermatigo.FreeGift.TextsSynced"));
            return await Configure();
        }

        // Ověříme JSON dřív, než cokoli uložíme — chybný zápis by jinak vyřadil banner z provozu.
        var invalid = new List<string>();
        if (!IsValidTierJson(model.TiersJson, allowEmpty: true))
            invalid.Add(await _localizationService.GetResourceAsync("Plugins.Fermatigo.FreeGift.TiersJson"));

        var perLanguage = new Dictionary<string, List<GiftTier>>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in model.LanguageTiers ?? new List<ConfigurationModel.LanguageTiersModel>())
        {
            if (string.IsNullOrWhiteSpace(row.TiersJson)) continue;   // prázdné = převezme výchozí
            var parsed = TryParseTiers(row.TiersJson);
            if (parsed == null) { invalid.Add(row.Name ?? row.Code ?? "?"); continue; }
            perLanguage[row.Code ?? string.Empty] = parsed;
        }

        if (invalid.Count > 0)
        {
            _notificationService.ErrorNotification(string.Format(
                await _localizationService.GetResourceAsync("Plugins.Fermatigo.FreeGift.TiersInvalid"),
                string.Join(", ", invalid)));
            return await Configure();
        }

        _settings.Enabled = model.Enabled;
        _settings.TiersJson = string.IsNullOrWhiteSpace(model.TiersJson) ? "[]" : model.TiersJson;
        _settings.AutoAddToCart = model.AutoAddToCart;
        _settings.GiftPrice = model.GiftPrice < 0m ? 0m : Math.Round(model.GiftPrice, 2);
        _settings.TiersJsonByLanguage = JsonSerializer.Serialize(perLanguage, JsonWriteOpts);
        await _settingService.SaveSettingAsync(_settings);

        _notificationService.SuccessNotification(
            await _localizationService.GetResourceAsync("Plugins.Fermatigo.FreeGift.SaveSuccess"));

        return await Configure();
    }

    private async Task<string> PrimaryCurrencyCodeAsync()
    {
        try
        {
            var currencySettings = Nop.Core.Infrastructure.EngineContext.Current.Resolve<Nop.Core.Domain.Directory.CurrencySettings>();
            var currencyService = Nop.Core.Infrastructure.EngineContext.Current.Resolve<Nop.Services.Directory.ICurrencyService>();
            return (await currencyService.GetCurrencyByIdAsync(currencySettings.PrimaryStoreCurrencyId))?.CurrencyCode ?? string.Empty;
        }
        catch { return string.Empty; }
    }

    private async Task<List<ConfigurationModel.LanguageTiersModel>> BuildLanguageTiersAsync()
    {
        Dictionary<string, List<GiftTier>>? stored = null;
        try
        {
            stored = JsonSerializer.Deserialize<Dictionary<string, List<GiftTier>>>(
                _settings.TiersJsonByLanguage ?? "{}", JsonOpts);
        }
        catch
        {
            // Poškozený obsah nesmí zabránit otevření nastavení — nabídneme prázdná pole.
        }

        var rows = new List<ConfigurationModel.LanguageTiersModel>();
        foreach (var language in await _languageService.GetAllLanguagesAsync(showHidden: true))
        {
            var code = FreeGiftService.TwoLetterCode(language.LanguageCulture, language.UniqueSeoCode);
            var hit = stored?.FirstOrDefault(kv => string.Equals(kv.Key, code, StringComparison.OrdinalIgnoreCase));
            rows.Add(new ConfigurationModel.LanguageTiersModel
            {
                LanguageId = language.Id,
                Code = code,
                Name = language.Name,
                TiersJson = hit?.Value is { Count: > 0 }
                    ? JsonSerializer.Serialize(hit.Value.Value, JsonWriteOpts)
                    : string.Empty
            });
        }
        return rows;
    }

    private static List<GiftTier>? TryParseTiers(string json)
    {
        try
        {
            var list = JsonSerializer.Deserialize<List<GiftTier>>(json, JsonOpts);
            return list == null ? null : list.OrderBy(t => t.Threshold).ToList();
        }
        catch { return null; }
    }

    private static bool IsValidTierJson(string json, bool allowEmpty)
    {
        if (string.IsNullOrWhiteSpace(json)) return allowEmpty;
        return TryParseTiers(json) != null;
    }
}
