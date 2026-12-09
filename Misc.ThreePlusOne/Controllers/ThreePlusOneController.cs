using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Domain.Cms;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Misc.ThreePlusOne.Domain;
using Nop.Plugin.Misc.ThreePlusOne.Services;
using Nop.Plugin.Misc.ThreePlusOne.Models;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Misc.ThreePlusOne.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class ThreePlusOneController : BasePluginController
{
    private readonly ICategoryService _categoryService;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly IPermissionService _permissionService;
    private readonly ISettingService _settingService;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IStoreContext _storeContext;
    private readonly IThreePlusOneService _threePlusOneService;
    private readonly IWorkContext _workContext;
    private readonly WidgetSettings _widgetSettings;
    private readonly ICurrencyService _currencyService;
    private readonly CurrencySettings _currencySettings;

    public ThreePlusOneController(ICategoryService categoryService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        IPermissionService permissionService,
        ISettingService settingService,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        IThreePlusOneService threePlusOneService,
        IWorkContext workContext,
        WidgetSettings widgetSettings,
        ICurrencyService currencyService,
        CurrencySettings currencySettings)
    {
        _categoryService = categoryService;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _permissionService = permissionService;
        _settingService = settingService;
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _threePlusOneService = threePlusOneService;
        _workContext = workContext;
        _widgetSettings = widgetSettings;
        _currencyService = currencyService;
        _currencySettings = currencySettings;
    }

    /// <summary>
    /// 2.4.0: minimální doplatek při platbě PV body pro každou měnu obchodu
    /// </summary>
    private async Task PrepareCurrencyMinimumsAsync(ConfigureModel model, ThreePlusOneSettings settings)
    {
        var primary = await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId);
        model.PrimaryCurrencyCode = primary?.CurrencyCode ?? "CZK";
        var saved = MinimumPaymentByCurrency.Parse(settings.MinimumPaymentByCurrency);

        foreach (var currency in (await _currencyService.GetAllCurrenciesAsync(showHidden: true))
            .Where(c => primary == null || c.Id != primary.Id)
            .OrderByDescending(c => c.Published).ThenBy(c => c.DisplayOrder))
        {
            model.CurrencyMinimums.Add(new ConfigureModel.CurrencyMinimumModel
            {
                Code = currency.CurrencyCode,
                Name = currency.Name,
                Published = currency.Published,
                Amount = saved.TryGetValue(currency.CurrencyCode, out var amount) ? amount : null,
                Converted = Math.Round(await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(settings.MinimumPaymentWithRewardPoints, currency), 2)
            });
        }
    }

    /// <summary>
    /// Doplní do modelu diagnostiku – hlavně jestli je plugin vůbec mezi aktivními widgety.
    /// Bez toho nop widget nikdy nevykreslí, i když je akce správně nastavená.
    /// </summary>
    private async Task PrepareDiagnosticsAsync(ConfigureModel model, ThreePlusOneSettings settings)
    {
        model.WidgetIsActive = _widgetSettings.ActiveWidgetSystemNames
            .Contains(ThreePlusOneDefaults.SystemName, StringComparer.InvariantCultureIgnoreCase);

        var rootIds = (settings.CategoryIds ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(id => int.TryParse(id, out var parsed) ? parsed : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        var resolved = new HashSet<int>(rootIds);
        if (settings.IncludeSubCategories)
        {
            foreach (var id in rootIds)
                foreach (var childId in await _categoryService.GetChildCategoryIdsAsync(id, showHidden: true))
                    resolved.Add(childId);
        }

        model.ResolvedCategoryCount = resolved.Count;

        try
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            var store = await _storeContext.GetCurrentStoreAsync();
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            var result = await _threePlusOneService.CalculateAsync(cart);

            model.CartDiagnostics = $"Váš košík: {cart.Count} řádků, {result.EligibleUnits} ks v akci, " +
                                    $"{result.FreeUnits} ks zdarma, sleva {result.DiscountAmountInclTax:N2} (s DPH).";
        }
        catch (Exception ex)
        {
            model.CartDiagnostics = $"Výpočet nad košíkem selhal: {ex.Message}";
        }
    }

    /// <summary>
    /// Zapíše plugin mezi aktivní widgety. Obchází standardní seznam Widgets,
    /// který u některých instalací tiše selže.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ActivateWidget()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(ThreePlusOneDefaults.SystemName, StringComparer.InvariantCultureIgnoreCase))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(ThreePlusOneDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
            await _settingService.ClearCacheAsync();
            _notificationService.SuccessNotification("Widget byl aktivován. Obnov košík na eshopu.");
        }
        else
        {
            _notificationService.WarningNotification("Widget už mezi aktivními je.");
        }

        return RedirectToAction(nameof(Configure));
    }

    private async Task PrepareCategoriesAsync(ConfigureModel model)
    {
        var categories = await _categoryService.GetAllCategoriesAsync(string.Empty, showHidden: true);
        var selected = (model.CategoryIds ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet();

        foreach (var category in categories)
        {
            model.AvailableCategories.Add(new SelectListItem
            {
                Text = await _categoryService.GetFormattedBreadCrumbAsync(category),
                Value = category.Id.ToString(),
                Selected = selected.Contains(category.Id.ToString())
            });
        }
    }

    public async Task<IActionResult> Configure()
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var storeId = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<ThreePlusOneSettings>(storeId);

        var model = new ConfigureModel
        {
            IsEnabled = settings.IsEnabled,
            CategoryIds = settings.CategoryIds,
            IncludeSubCategories = settings.IncludeSubCategories,
            BuyQuantity = settings.BuyQuantity,
            FreeQuantity = settings.FreeQuantity,
            MaxFreeItemsPerOrder = settings.MaxFreeItemsPerOrder,
            RankingPriceModeId = (int)settings.RankingPriceMode,
            CreditModeId = (int)settings.CreditMode,
            ShowWidgetInCart = settings.ShowWidgetInCart,
            CartWidgetZone = settings.CartWidgetZone,
            PulseWhenEligible = settings.PulseWhenEligible,
            RewriteShippingRow = settings.RewriteShippingRow,
            FreeShippingLabel = settings.FreeShippingLabel,
            FreeShippingThreshold = settings.FreeShippingThreshold,
            ShippingRowSelector = settings.ShippingRowSelector,
            PlacementSelector = settings.PlacementSelector,
            PlacementMode = settings.PlacementMode,
            ShowWidgetOnProductPage = settings.ShowWidgetOnProductPage,
            ShowFreeProductName = settings.ShowFreeProductName,
            ExcludeFreeItemsFromPv = settings.ExcludeFreeItemsFromPv,
            UseDemoPv = settings.UseDemoPv,
            ShowPvBadgeInCatalog = settings.ShowPvBadgeInCatalog,
            IgnoreOtherOrderTotalDiscount = settings.IgnoreOtherOrderTotalDiscount,
            MinimumPaymentWithRewardPoints = settings.MinimumPaymentWithRewardPoints,
            FreeTextVariant = settings.FreeTextVariant,
            SubTotalDiscountLabel = settings.SubTotalDiscountLabel,
            EmitDiagnostics = settings.EmitDiagnostics,
            AccentColor = settings.AccentColor,
            InkColor = settings.InkColor
        };

        await PrepareCategoriesAsync(model);
        await PrepareDiagnosticsAsync(model, settings);
        await PrepareCurrencyMinimumsAsync(model, settings);

        return View("~/Plugins/Misc.ThreePlusOne/Views/ThreePlusOne/Configure.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> Configure(ConfigureModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS))
            return AccessDeniedView();

        var storeId = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var settings = await _settingService.LoadSettingAsync<ThreePlusOneSettings>(storeId);

        settings.IsEnabled = model.IsEnabled;
        settings.CategoryIds = model.CategoryIds ?? string.Empty;
        settings.IncludeSubCategories = model.IncludeSubCategories;
        settings.BuyQuantity = Math.Max(1, model.BuyQuantity);
        settings.FreeQuantity = Math.Max(1, model.FreeQuantity);
        settings.MaxFreeItemsPerOrder = Math.Max(0, model.MaxFreeItemsPerOrder);
        settings.RankingPriceMode = (RankingPriceMode)model.RankingPriceModeId;
        settings.CreditMode = (CreditMode)model.CreditModeId;
        settings.ShowWidgetInCart = model.ShowWidgetInCart;
        settings.CartWidgetZone = string.IsNullOrWhiteSpace(model.CartWidgetZone)
            ? "order_summary_content_before"
            : model.CartWidgetZone;
        settings.PulseWhenEligible = model.PulseWhenEligible;
        settings.RewriteShippingRow = model.RewriteShippingRow;
        settings.FreeShippingLabel = string.IsNullOrWhiteSpace(model.FreeShippingLabel) ? "Zdarma" : model.FreeShippingLabel.Trim();
        settings.FreeShippingThreshold = Math.Max(decimal.Zero, model.FreeShippingThreshold);
        settings.ShippingRowSelector = string.IsNullOrWhiteSpace(model.ShippingRowSelector)
            ? ".shipping-cost .cart-total-right"
            : model.ShippingRowSelector.Trim();
        settings.PlacementSelector = (model.PlacementSelector ?? string.Empty).Trim();
        settings.PlacementMode = model.PlacementMode == "after" ? "after" : "before";
        settings.ShowWidgetOnProductPage = model.ShowWidgetOnProductPage;
        settings.ShowFreeProductName = model.ShowFreeProductName;
        settings.ExcludeFreeItemsFromPv = model.ExcludeFreeItemsFromPv;
        settings.UseDemoPv = model.UseDemoPv;
        settings.ShowPvBadgeInCatalog = model.ShowPvBadgeInCatalog;
        settings.IgnoreOtherOrderTotalDiscount = model.IgnoreOtherOrderTotalDiscount;
        settings.MinimumPaymentWithRewardPoints = Math.Max(decimal.Zero, model.MinimumPaymentWithRewardPoints);
        var primaryCode = (await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId))?.CurrencyCode ?? string.Empty;
        settings.MinimumPaymentByCurrency = MinimumPaymentByCurrency.Format((model.CurrencyMinimums ?? new())
            .Where(c => c.Amount.HasValue && !string.IsNullOrWhiteSpace(c.Code)
                && !c.Code.Equals(primaryCode, StringComparison.OrdinalIgnoreCase))
            .GroupBy(c => c.Code.Trim().ToUpperInvariant())
            .ToDictionary(g => g.Key, g => Math.Max(decimal.Zero, g.First().Amount!.Value)));
        settings.FreeTextVariant = model.FreeTextVariant == 1 ? 1 : 0;
        settings.SubTotalDiscountLabel = string.IsNullOrWhiteSpace(model.SubTotalDiscountLabel)
            ? ThreePlusOneDefaults.DefaultDiscountLabel
            : model.SubTotalDiscountLabel.Trim();
        settings.EmitDiagnostics = model.EmitDiagnostics;
        settings.AccentColor = string.IsNullOrWhiteSpace(model.AccentColor) ? "#A6CE38" : model.AccentColor;
        settings.InkColor = string.IsNullOrWhiteSpace(model.InkColor) ? "#001B54" : model.InkColor;

        await _settingService.SaveSettingAsync(settings, storeId);
        await _settingService.ClearCacheAsync();

        //popisek řádku slevy v košíku a na objednávce: přepisujeme jádrový textový zdroj jen v češtině,
        //ostatní jazyky mají vlastní překlad (Jazyky → Textové zdroje) a uložením nastavení se nemění
        await _localizationService.AddOrUpdateLocaleResourceAsync(ThreePlusOneDefaults.CartDiscountLabelResource, settings.SubTotalDiscountLabel, ThreePlusOneDefaults.LabelLanguageCulture);
        await _localizationService.AddOrUpdateLocaleResourceAsync(ThreePlusOneDefaults.OrderDiscountLabelResource, settings.SubTotalDiscountLabel, ThreePlusOneDefaults.LabelLanguageCulture);

        _notificationService.SuccessNotification("Nastavení akce 3+1 bylo uloženo.");

        return await Configure();
    }
}
