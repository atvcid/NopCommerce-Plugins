using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Localization;
using Nop.Services.Catalog;
using Nop.Services.Localization;

namespace Fermatigo.ProductMarks.Services;

/// <summary>
/// Doplní vestavěné překlady do lokalizací možností atributů Piktogramy a Štítky
/// a jazykový řetězec popisku. Přepisuje jen prázdná místa, překlady z adminu zůstanou.
/// Díky tomu je v adminu u každého jazyka vidět předvyplněný text, který jde upravit.
/// </summary>
public class MarksTranslationSeeder
{
    public const string ListLabelResource = "Plugins.Fermatigo.ProductMarks.Pictograms.Label";

    private readonly ILanguageService _languageService;
    private readonly ILocalizationService _localizationService;
    private readonly ILocalizedEntityService _localizedEntityService;
    private readonly ISpecificationAttributeService _specificationAttributeService;

    public MarksTranslationSeeder(
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        ISpecificationAttributeService specificationAttributeService)
    {
        _languageService = languageService;
        _localizationService = localizationService;
        _localizedEntityService = localizedEntityService;
        _specificationAttributeService = specificationAttributeService;
    }

    public async Task SeedAllAsync(ProductMarksSettings settings)
    {
        foreach (var language in await _languageService.GetAllLanguagesAsync(showHidden: true))
            await SeedLanguageAsync(language, settings);
    }

    public async Task SeedLanguageAsync(Language language, ProductMarksSettings settings)
    {
        var culture = language.LanguageCulture;
        if (!ProductMarksTranslations.HasCulture(culture))
            return;

        var label = ProductMarksTranslations.GetExact(ProductMarksTranslations.ListLabelKey, culture);
        var currentLabel = await _localizationService.GetResourceAsync(ListLabelResource, language.Id,
            logIfNotFound: false, defaultValue: string.Empty, returnEmptyIfNotFound: true);
        if (!string.IsNullOrEmpty(label) && string.IsNullOrEmpty(currentLabel))
            await _localizationService.AddOrUpdateLocaleResourceAsync(
                new Dictionary<string, string> { [ListLabelResource] = label }, language.Id);

        /* základní názvy možností jsou česky, do češtiny se lokalizace neukládá */
        if (ProductMarksTranslations.Lang(culture) == ProductMarksTranslations.BaseCulture)
            return;

        foreach (var attributeId in new[] { settings.PictogramAttributeId, settings.BadgeAttributeId })
        {
            if (attributeId <= 0)
                continue;
            foreach (var option in await _specificationAttributeService.GetSpecificationAttributeOptionsBySpecificationAttributeAsync(attributeId))
            {
                var text = ProductMarksTranslations.GetExact(option.Name, culture);
                if (string.IsNullOrEmpty(text) || text == option.Name)
                    continue;
                var current = await _localizedEntityService.GetLocalizedValueAsync(language.Id, option.Id,
                    nameof(SpecificationAttributeOption), nameof(SpecificationAttributeOption.Name));
                if (string.IsNullOrEmpty(current))
                    await _localizedEntityService.SaveLocalizedValueAsync(option, o => o.Name, text, language.Id);
            }
        }
    }
}
