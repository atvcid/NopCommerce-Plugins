using Nop.Core.Domain.Localization;
using Nop.Core.Events;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Events;
using Nop.Services.Localization;

namespace Fermatigo.ProductMarks.Services;

/// <summary>Po přidání nového jazyka do e-shopu doplní vestavěné překlady i pro něj.</summary>
public class LanguageInsertedConsumer : IConsumer<EntityInsertedEvent<Language>>
{
    private readonly ISettingService _settingService;
    private readonly ILanguageService _languageService;
    private readonly ILocalizationService _localizationService;
    private readonly ILocalizedEntityService _localizedEntityService;
    private readonly ISpecificationAttributeService _specificationAttributeService;

    public LanguageInsertedConsumer(
        ISettingService settingService,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        ISpecificationAttributeService specificationAttributeService)
    {
        _settingService = settingService;
        _languageService = languageService;
        _localizationService = localizationService;
        _localizedEntityService = localizedEntityService;
        _specificationAttributeService = specificationAttributeService;
    }

    public async Task HandleEventAsync(EntityInsertedEvent<Language> eventMessage)
    {
        var settings = await _settingService.LoadSettingAsync<ProductMarksSettings>();
        if (settings.PictogramAttributeId <= 0 && settings.BadgeAttributeId <= 0)
            return;
        await new MarksTranslationSeeder(_languageService, _localizationService, _localizedEntityService, _specificationAttributeService)
            .SeedLanguageAsync(eventMessage.Entity, settings);
    }
}
