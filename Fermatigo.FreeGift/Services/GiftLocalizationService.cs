using Fermatigo.FreeGift.Infrastructure;
using Nop.Services.Localization;

namespace Fermatigo.FreeGift.Services;

/// <summary>
/// Správa textů pluginu — popisky administrace a přeložené texty banneru.
///
/// Záměrně jde o samostatnou službu, ne o metody na třídě pluginu: tu nopCommerce nevystavuje
/// v kontejneru, takže by ji nešlo injektovat do kontroleru.
/// </summary>
public class GiftLocalizationService
{
    private readonly ILocalizationService _localizationService;
    private readonly ILanguageService _languageService;

    public GiftLocalizationService(
        ILocalizationService localizationService,
        ILanguageService languageService)
    {
        _localizationService = localizationService;
        _languageService = languageService;
    }

    /// <summary>Popisky administrace (jen česky — administraci obsluhuje provozovatel).</summary>
    public async Task AddOrUpdateAdminResourcesAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Fermatigo.FreeGift.Enabled"] = "Povolit plugin",
            ["Plugins.Fermatigo.FreeGift.Enabled.Hint"] = "Hlavní vypínač. Po vypnutí se banner nikde nezobrazí (v košíku ani u produktu).",
            ["Plugins.Fermatigo.FreeGift.TiersJson"] = "Úrovně — výchozí",
            ["Plugins.Fermatigo.FreeGift.TiersJson.Hint"] = "Použije se pro jazyky, které nemají vlastní nastavení. Pole objektů {\"Threshold\":částka, \"ProductId\":ID produktu, \"Label\":\"název dárku\"}, volitelně \"Currency\":\"EUR\" (jinak hlavní měna obchodu). Úrovně se řadí podle částky automaticky.",
            ["Plugins.Fermatigo.FreeGift.AutoAddToCart"] = "Automaticky přidat do košíku",
            ["Plugins.Fermatigo.FreeGift.GiftPrice"] = "Cena dárku v košíku",
            ["Plugins.Fermatigo.FreeGift.GiftPrice.Hint"] = "Kolik zákazník za dárek zaplatí (1 ks), v hlavní měně obchodu. V jiné měně se přepočte kurzem (1 Kč je asi 0,04 €). Dárek může být běžný produkt s plnou cenou: rozdíl se v košíku ukáže jako sleva „Ušetřili jste“. Akce 3+1 dárek nepočítá a PV body za něj nenáleží.",
            ["Plugins.Fermatigo.FreeGift.AutoAddToCart.Hint"] = "Po dosažení úrovně plugin sám vloží dárek do košíku. Při vypnutí jen ukazuje postup.",
            ["Plugins.Fermatigo.FreeGift.SaveSuccess"] = "Nastavení uloženo.",
            ["Plugins.Fermatigo.FreeGift.TiersInvalid"] = "Nastavení nebylo uloženo — chybný formát JSON u: {0}",
            ["Plugins.Fermatigo.FreeGift.TextsSynced"] = "Texty banneru byly doplněny do všech jazyků obchodu."
        });
    }

    /// <summary>
    /// Přepíše texty banneru výchozími překlady ve všech jazycích obchodu.
    /// Ručně upravené texty tím zmizí — spouští se jen tlačítkem v nastavení.
    /// Jazyk bez připraveného překladu dostane angličtinu.
    /// </summary>
    public async Task SyncPublicTextsAsync()
    {
        foreach (var language in await _languageService.GetAllLanguagesAsync(showHidden: true))
        {
            var code = FreeGiftService.TwoLetterCode(language.LanguageCulture, language.UniqueSeoCode);
            await _localizationService.AddOrUpdateLocaleResourceAsync(GiftTranslations.For(code), language.Id);
        }
    }

    /// <summary>
    /// Doplní pouze texty, které v daném jazyce chybí. Ručně upravené texty nechá být.
    /// Používá se po aktualizaci pluginu a při otevření nastavení.
    /// </summary>
    public async Task EnsurePublicTextsAsync()
    {
        foreach (var language in await _languageService.GetAllLanguagesAsync(showHidden: true))
        {
            var code = FreeGiftService.TwoLetterCode(language.LanguageCulture, language.UniqueSeoCode);
            var missing = new Dictionary<string, string>();

            foreach (var pair in GiftTranslations.For(code))
            {
                var existing = await _localizationService.GetResourceAsync(
                    pair.Key, language.Id, logIfNotFound: false, defaultValue: string.Empty);
                if (string.IsNullOrEmpty(existing))
                    missing[pair.Key] = pair.Value;
            }

            if (missing.Count > 0)
                await _localizationService.AddOrUpdateLocaleResourceAsync(missing, language.Id);
        }
    }
}
