using Fermatigo.ProductMarks.Models;
using Fermatigo.ProductMarks.Services;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Web.Framework.Components;
using Nop.Web.Models.Catalog;

namespace Fermatigo.ProductMarks.Components;

public class ProductMarksViewComponent : NopViewComponent
{
    private const string ViewsPath = "~/Plugins/Fermatigo.ProductMarks/Views/";

    private readonly ProductMarksSettings _settings;
    private readonly ISpecificationAttributeService _specificationAttributeService;
    private readonly ILocalizationService _localizationService;
    private readonly IPictureService _pictureService;
    private readonly IProductService _productService;
    private readonly IWorkContext _workContext;

    public ProductMarksViewComponent(
        ProductMarksSettings settings,
        ISpecificationAttributeService specificationAttributeService,
        ILocalizationService localizationService,
        IPictureService pictureService,
        IProductService productService,
        IWorkContext workContext)
    {
        _workContext = workContext;
        _productService = productService;
        _settings = settings;
        _specificationAttributeService = specificationAttributeService;
        _localizationService = localizationService;
        _pictureService = pictureService;
    }

    /// <summary>Možnosti daného atributu, které má produkt přiřazené, v pořadí z produktu.</summary>
    private async Task<IList<SpecificationAttributeOption>> GetProductOptionsAsync(int productId, int attributeId)
    {
        if (productId <= 0 || attributeId <= 0)
            return new List<SpecificationAttributeOption>();

        var options = (await _specificationAttributeService.GetSpecificationAttributeOptionsBySpecificationAttributeAsync(attributeId))
            .ToDictionary(o => o.Id);
        if (!options.Any())
            return new List<SpecificationAttributeOption>();

        var mappings = await _specificationAttributeService.GetProductSpecificationAttributesAsync(productId);
        return mappings
            .Where(m => options.ContainsKey(m.SpecificationAttributeOptionId))
            .OrderBy(m => m.DisplayOrder)
            .Select(m => options[m.SpecificationAttributeOptionId])
            .DistinctBy(o => o.Id)
            .ToList();
    }

    /// <summary>
    /// Název možnosti v jazyce návštěvníka: překlad z adminu, jinak vestavěný překlad
    /// (pro neznámý jazyk anglicky), jinak základní název možnosti.
    /// </summary>
    private async Task<string> TranslateAsync(SpecificationAttributeOption option, Language language)
    {
        var localized = await _localizationService.GetLocalizedAsync(option, o => o.Name, language.Id,
            returnDefaultValue: false, ensureTwoPublishedLanguages: false);
        if (!string.IsNullOrWhiteSpace(localized))
            return localized;
        return ProductMarksTranslations.Get(option.Name, language.LanguageCulture) ?? option.Name;
    }

    private async Task<IList<MarkItem>> GetBadgesAsync(int productId, bool markAsNew)
    {
        var language = await _workContext.GetWorkingLanguageAsync();
        var items = new List<MarkItem>();
        foreach (var option in await GetProductOptionsAsync(productId, _settings.BadgeAttributeId))
            items.Add(new MarkItem { Name = await TranslateAsync(option, language), Slug = ProductMarksDefaults.Slug(option.Name) });

        var newSlug = ProductMarksDefaults.Slug(ProductMarksDefaults.NewBadgeName);
        if (markAsNew && _settings.NewBadgeFromMarkAsNew && items.All(i => i.Slug != newSlug))
        {
            /* text automatické Novinky bereme z možnosti Novinka, aby platil její překlad z adminu */
            var newOption = _settings.BadgeAttributeId > 0
                ? (await _specificationAttributeService.GetSpecificationAttributeOptionsBySpecificationAttributeAsync(_settings.BadgeAttributeId))
                    .FirstOrDefault(o => ProductMarksDefaults.Slug(o.Name) == newSlug)
                : null;
            var newName = newOption != null
                ? await TranslateAsync(newOption, language)
                : ProductMarksTranslations.Get(ProductMarksDefaults.NewBadgeName, language.LanguageCulture) ?? ProductMarksDefaults.NewBadgeName;
            items.Insert(0, new MarkItem { Name = newName, Slug = newSlug });
        }

        return items;
    }

    private async Task<IList<MarkItem>> GetPictogramsAsync(int productId)
    {
        var pictures = _settings.GetPictures();
        var defaults = ProductMarksDefaults.DefaultPictograms
            .ToDictionary(p => ProductMarksDefaults.Slug(p.Name), p => p.Icon);

        var language = await _workContext.GetWorkingLanguageAsync();
        var items = new List<MarkItem>();
        foreach (var option in await GetProductOptionsAsync(productId, _settings.PictogramAttributeId))
        {
            var slug = ProductMarksDefaults.Slug(option.Name);
            string icon;
            if (pictures.TryGetValue(option.Id, out var pictureId))
                icon = await _pictureService.GetPictureUrlAsync(pictureId, 160, showDefaultPicture: false);
            else
                icon = string.Empty;
            if (string.IsNullOrEmpty(icon))
                icon = ProductMarksDefaults.IconsPath + (defaults.TryGetValue(slug, out var file) ? file : ProductMarksDefaults.FallbackIcon);

            items.Add(new MarkItem { Name = await TranslateAsync(option, language), Slug = slug, IconUrl = icon });
        }
        return items;
    }

    /// <summary>
    /// Podnázev na kartě: u produktu atribut „Podnázev na kartě“, buď typ Vlastní text (hodnota
    /// u produktu, případně její překlad v jazykových záložkách), nebo možnost atributu (překlad
    /// z jazykových záložek možnosti).
    /// </summary>
    private async Task<string> GetSubtitleAsync(int productId)
    {
        if (productId <= 0 || _settings.SubtitleAttributeId <= 0)
            return string.Empty;
        var options = (await _specificationAttributeService.GetSpecificationAttributeOptionsBySpecificationAttributeAsync(_settings.SubtitleAttributeId))
            .ToDictionary(o => o.Id);
        if (!options.Any())
            return string.Empty;
        var mapping = (await _specificationAttributeService.GetProductSpecificationAttributesAsync(productId))
            .Where(m => options.ContainsKey(m.SpecificationAttributeOptionId))
            .OrderBy(m => m.DisplayOrder)
            .FirstOrDefault();
        if (mapping == null)
            return string.Empty;

        var language = await _workContext.GetWorkingLanguageAsync();
        if (mapping.AttributeType != SpecificationAttributeType.Option)
        {
            var custom = await _localizationService.GetLocalizedAsync(mapping, m => m.CustomValue, language.Id);
            return (custom ?? string.Empty).Trim();
        }
        var option = options[mapping.SpecificationAttributeOptionId];
        var name = await _localizationService.GetLocalizedAsync(option, o => o.Name, language.Id);
        return string.Equals(option.Name, ProductMarksDefaults.SubtitleCustomOption, StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : (name ?? string.Empty).Trim();
    }

    /// <summary>Popisek seznamu piktogramů pro čtečky obrazovky v jazyce návštěvníka.</summary>
    private async Task<string> GetListLabelAsync()
    {
        var language = await _workContext.GetWorkingLanguageAsync();
        var label = await _localizationService.GetResourceAsync(MarksTranslationSeeder.ListLabelResource, language.Id,
            logIfNotFound: false, defaultValue: string.Empty, returnEmptyIfNotFound: true);
        return !string.IsNullOrWhiteSpace(label)
            ? label
            : ProductMarksTranslations.Get(ProductMarksTranslations.ListLabelKey, language.LanguageCulture) ?? string.Empty;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        if (widgetZone == ProductMarksDefaults.ProductBoxZone && additionalData is ProductOverviewModel box)
        {
            var badges = await GetBadgesAsync(box.Id, box.MarkAsNew);
            var subtitle = await GetSubtitleAsync(box.Id);
            return badges.Any() || subtitle.Length > 0
                ? View(ViewsPath + "Badges.cshtml", new BadgesModel { Place = "box", Items = badges, Subtitle = subtitle })
                : Content(string.Empty);
        }

        if (additionalData is not ProductDetailsModel product)
            return Content(string.Empty);

        if (widgetZone == ProductMarksDefaults.BeforePicturesZone)
        {
            if (!_settings.BadgesOnProductDetail)
                return Content(string.Empty);
            /* ProductDetailsModel nemá MarkAsNew, termín Označit jako nový vyhodnotíme z produktu */
            var entity = await _productService.GetProductByIdAsync(product.Id);
            var now = DateTime.UtcNow;
            var markAsNew = entity != null && entity.MarkAsNew
                && (!entity.MarkAsNewStartDateTimeUtc.HasValue || entity.MarkAsNewStartDateTimeUtc.Value <= now)
                && (!entity.MarkAsNewEndDateTimeUtc.HasValue || entity.MarkAsNewEndDateTimeUtc.Value >= now);
            var badges = await GetBadgesAsync(product.Id, markAsNew);
            return badges.Any()
                ? View(ViewsPath + "Badges.cshtml", new BadgesModel { Place = "detail", Items = badges })
                : Content(string.Empty);
        }

        if (widgetZone == ProductMarksDefaults.AfterPicturesZone)
        {
            var pictograms = await GetPictogramsAsync(product.Id);
            return pictograms.Any()
                ? View(ViewsPath + "Pictograms.cshtml", new PictogramsModel { Items = pictograms, Label = await GetListLabelAsync() })
                : Content(string.Empty);
        }

        return Content(string.Empty);
    }
}
