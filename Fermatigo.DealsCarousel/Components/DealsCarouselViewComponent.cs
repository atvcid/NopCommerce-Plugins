using Nop.Web.Models.Catalog;
using Fermatigo.DealsCarousel.Models;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Seo;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Factories;
using Nop.Web.Framework.Components;

namespace Fermatigo.DealsCarousel.Components;

public class DealsCarouselViewComponent : NopViewComponent
{
    private readonly DealsCarouselSettings _settings;
    private readonly IProductService _productService;
    private readonly IProductModelFactory _productModelFactory;
    private readonly IStoreContext _storeContext;
    private readonly ICategoryService _categoryService;
    private readonly IUrlRecordService _urlRecordService;
    private readonly INopUrlHelper _nopUrlHelper;

    public DealsCarouselViewComponent(
        DealsCarouselSettings settings,
        IProductService productService,
        IProductModelFactory productModelFactory,
        IStoreContext storeContext,
        ICategoryService categoryService,
        IUrlRecordService urlRecordService,
        INopUrlHelper nopUrlHelper)
    {
        _categoryService = categoryService;
        _urlRecordService = urlRecordService;
        _nopUrlHelper = nopUrlHelper;
        _settings = settings;
        _productService = productService;
        _productModelFactory = productModelFactory;
        _storeContext = storeContext;
    }

    /// <summary>
    /// Do velké dlaždice Bento dá při každém načtení stránky jiný produkt: náhodně vybraný,
    /// ale nikdy ten, který byl na prvním místě minule (pamatuje si ho cookie prohlížeče).
    /// Ostatní produkty si drží pořadí z kategorie.
    /// </summary>
    private List<ProductOverviewModel> RotateFirst(List<ProductOverviewModel> items)
    {
        if (items.Count < 2)
            return items;

        var http = HttpContext;
        var lastId = int.TryParse(http?.Request.Cookies[DealsCarouselDefaults.FirstProductCookie], out var id) ? id : 0;
        var candidates = Enumerable.Range(0, items.Count).Where(i => items[i].Id != lastId).ToList();
        var pick = candidates[Random.Shared.Next(candidates.Count)];

        var first = items[pick];
        var result = new List<ProductOverviewModel>(items.Count) { first };
        result.AddRange(items.Where((_, i) => i != pick));

        if (http != null && !http.Response.HasStarted)
            http.Response.Cookies.Append(DealsCarouselDefaults.FirstProductCookie, first.Id.ToString(),
            new Microsoft.AspNetCore.Http.CookieOptions { HttpOnly = true, IsEssential = true, SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax, MaxAge = TimeSpan.FromDays(1) });
        return result;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        if (!_settings.Enabled || _settings.CategoryId <= 0)
            return Content(string.Empty);

        var store = await _storeContext.GetCurrentStoreAsync();
        var products = await _productService.SearchProductsAsync(
            pageIndex: 0,
            pageSize: Math.Clamp(_settings.MaxProducts, 1, 48),
            categoryIds: new List<int> { _settings.CategoryId },
            storeId: store.Id,
            visibleIndividuallyOnly: true,
            orderBy: ProductSortingEnum.Position);

        if (!products.Any())
            return Content(string.Empty);

        var categoryUrl = string.Empty;
        var category = await _categoryService.GetCategoryByIdAsync(_settings.CategoryId);
        if (category != null)
            categoryUrl = await _nopUrlHelper.RouteGenericUrlAsync<Category>(new { SeName = await _urlRecordService.GetSeNameAsync(category) });

        var overviews = (await _productModelFactory.PrepareProductOverviewModelsAsync(products)).ToList();
        if (_settings.Layout == DealsCarouselDefaults.LayoutBento)
            overviews = RotateFirst(overviews);

        var model = new PublicInfoModel
        {
            CategoryUrl = categoryUrl,
            Title = _settings.Title,
            Layout = _settings.Layout,
            ShowPv = _settings.ShowPv,
            Products = overviews
        };

        return View("~/Plugins/Fermatigo.DealsCarousel/Views/PublicInfo.cshtml", model);
    }
}
