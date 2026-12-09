using Fermatigo.ProductMarks.Components;
using Fermatigo.ProductMarks.Services;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Cms;
using Nop.Services.Catalog;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;

namespace Fermatigo.ProductMarks;

public class ProductMarksPlugin : BasePlugin, IWidgetPlugin
{
    private const string ResourcePrefix = "Plugins.Fermatigo.ProductMarks";

    private readonly ISettingService _settingService;
    private readonly ILocalizationService _localizationService;
    private readonly ISpecificationAttributeService _specificationAttributeService;
    private readonly ILanguageService _languageService;
    private readonly ILocalizedEntityService _localizedEntityService;
    private readonly IWebHelper _webHelper;
    private readonly WidgetSettings _widgetSettings;

    public ProductMarksPlugin(
        ISettingService settingService,
        ILocalizationService localizationService,
        ISpecificationAttributeService specificationAttributeService,
        ILanguageService languageService,
        ILocalizedEntityService localizedEntityService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings)
    {
        _settingService = settingService;
        _localizationService = localizationService;
        _specificationAttributeService = specificationAttributeService;
        _languageService = languageService;
        _localizedEntityService = localizedEntityService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
    }

    public bool HideInWidgetList => false;

    public override string GetConfigurationPageUrl()
        => $"{_webHelper.GetStoreLocation()}Admin/FmMarks/Configure";

    public Task<IList<string>> GetWidgetZonesAsync()
        => Task.FromResult<IList<string>>(new List<string>
        {
            ProductMarksDefaults.ProductBoxZone,
            ProductMarksDefaults.BeforePicturesZone,
            ProductMarksDefaults.AfterPicturesZone
        });

    public Type GetWidgetViewComponent(string widgetZone) => typeof(ProductMarksViewComponent);

    /// <summary>Najde atribut podle názvu, nebo ho založí i s výchozími možnostmi.</summary>
    private async Task<int> EnsureAttributeAsync(int currentId, string name, IEnumerable<string> options, int displayOrder)
    {
        SpecificationAttribute? attribute = currentId > 0
            ? await _specificationAttributeService.GetSpecificationAttributeByIdAsync(currentId)
            : null;
        if (attribute == null)
        {
            var all = await _specificationAttributeService.GetSpecificationAttributesAsync();
            attribute = all.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
        }
        if (attribute == null)
        {
            attribute = new SpecificationAttribute { Name = name, DisplayOrder = displayOrder };
            await _specificationAttributeService.InsertSpecificationAttributeAsync(attribute);
        }

        var existing = await _specificationAttributeService.GetSpecificationAttributeOptionsBySpecificationAttributeAsync(attribute.Id);
        var order = existing.Count;
        foreach (var option in options)
        {
            if (existing.Any(o => string.Equals(o.Name, option, StringComparison.OrdinalIgnoreCase)))
                continue;
            await _specificationAttributeService.InsertSpecificationAttributeOptionAsync(new SpecificationAttributeOption
            {
                SpecificationAttributeId = attribute.Id,
                Name = option,
                DisplayOrder = ++order
            });
        }
        return attribute.Id;
    }

    private async Task EnsureDataAsync()
    {
        var settings = await _settingService.LoadSettingAsync<ProductMarksSettings>();
        settings.PictogramAttributeId = await EnsureAttributeAsync(settings.PictogramAttributeId,
            ProductMarksDefaults.PictogramAttributeName, ProductMarksDefaults.DefaultPictograms.Select(p => p.Name), 100);
        settings.BadgeAttributeId = await EnsureAttributeAsync(settings.BadgeAttributeId,
            ProductMarksDefaults.BadgeAttributeName, ProductMarksDefaults.DefaultBadges, 101);
        settings.SubtitleAttributeId = await EnsureAttributeAsync(settings.SubtitleAttributeId,
            ProductMarksDefaults.SubtitleAttributeName, new[] { ProductMarksDefaults.SubtitleCustomOption }, 102);
        await _settingService.SaveSettingAsync(settings);
        await SeedTranslationsAsync(settings);
    }

    /// <summary>Doplní vestavěné překlady pro všechny jazyky e-shopu (jen prázdná místa).</summary>
    private Task SeedTranslationsAsync(ProductMarksSettings settings)
        => new MarksTranslationSeeder(_languageService, _localizationService, _localizedEntityService, _specificationAttributeService)
            .SeedAllAsync(settings);

    private Task AddResourcesAsync()
        => _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            [ResourcePrefix + ".NewBadgeFromMarkAsNew"] = "Novinka podle „Označit jako nový“",
            [ResourcePrefix + ".NewBadgeFromMarkAsNew.Hint"] = "Štítek Novinka se ukáže i u produktů, které mají v adminu zaškrtnuté Označit jako nový (v zadaném termínu), bez nastavení ve specifikaci.",
            [ResourcePrefix + ".BadgesOnProductDetail"] = "Štítky i na detailu produktu",
            [ResourcePrefix + ".BadgesOnProductDetail.Hint"] = "Štítky se ukážou také v rohu hlavní fotky na stránce produktu, nejen na kartách."
        });

    public override async Task InstallAsync()
    {
        await EnsureDataAsync();

        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(ProductMarksDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(ProductMarksDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await AddResourcesAsync();
        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await AddResourcesAsync();
        /* doplní nové výchozí štítky a piktogramy (např. Výhodné balení) a jejich překlady */
        await EnsureDataAsync();
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    /// <summary>Odinstalace maže nastavení a texty. Atributy Piktogramy a Štítky i jejich
    /// přiřazení k produktům zůstanou, aby se o ně produkty nepřipravily.</summary>
    public override async Task UninstallAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Remove(ProductMarksDefaults.SystemName))
            await _settingService.SaveSettingAsync(_widgetSettings);

        await _settingService.DeleteSettingAsync<ProductMarksSettings>();
        await _localizationService.DeleteLocaleResourcesAsync(ResourcePrefix);
        await base.UninstallAsync();
    }
}
