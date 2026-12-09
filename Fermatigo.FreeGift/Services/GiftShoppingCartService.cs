using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Orders;
using Nop.Core.Events;
using Nop.Data;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Shipping.Date;
using Nop.Services.Stores;

namespace Fermatigo.FreeGift.Services;

/// <summary>
/// 2.3.0: cena dárkového řádku v košíku. Řádek označený pluginem (FmFreeGift) stojí
/// <see cref="FermatigoFreeGiftSettings.GiftPrice"/> za kus (v hlavní měně obchodu, výchozí 1 Kč;
/// v jiné měně ho nopCommerce přepočte kurzem). Rozdíl proti běžné ceně produktu vracíme jako
/// slevu, takže košík u dárku ukáže „Ušetřili jste“ a objednávka uloží cenu dárku i slevu.
/// Cena bez slev (includeDiscounts = false) zůstává katalogová. Ostatní řádky se nemění.
/// </summary>
public class GiftShoppingCartService : ShoppingCartService
{
    private readonly FermatigoFreeGiftSettings _giftSettings;
    private readonly IGenericAttributeService _giftAttributes;
    private readonly IStoreContext _giftStoreContext;

    public GiftShoppingCartService(
        CatalogSettings catalogSettings,
        IAclService aclService,
        IActionContextAccessor actionContextAccessor,
        IAttributeParser<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeParser,
        IAttributeService<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeService,
        ICurrencyService currencyService,
        ICustomerService customerService,
        IDateRangeService dateRangeService,
        IDateTimeHelper dateTimeHelper,
        IEventPublisher eventPublisher,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        ILocalizationService localizationService,
        IPermissionService permissionService,
        IPriceCalculationService priceCalculationService,
        IPriceFormatter priceFormatter,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductService productService,
        IRepository<ShoppingCartItem> sciRepository,
        IShippingService shippingService,
        IShortTermCacheManager shortTermCacheManager,
        IStaticCacheManager staticCacheManager,
        IStoreContext storeContext,
        IStoreService storeService,
        IStoreMappingService storeMappingService,
        IUrlHelperFactory urlHelperFactory,
        IUrlRecordService urlRecordService,
        IWorkContext workContext,
        OrderSettings orderSettings,
        ShoppingCartSettings shoppingCartSettings,
        FermatigoFreeGiftSettings giftSettings)
        : base(catalogSettings, aclService, actionContextAccessor, checkoutAttributeParser, checkoutAttributeService,
            currencyService, customerService, dateRangeService, dateTimeHelper, eventPublisher, genericAttributeService,
            giftCardService, localizationService, permissionService, priceCalculationService, priceFormatter,
            productAttributeParser, productAttributeService, productService, sciRepository, shippingService,
            shortTermCacheManager, staticCacheManager, storeContext, storeService, storeMappingService, urlHelperFactory,
            urlRecordService, workContext, orderSettings, shoppingCartSettings)
    {
        _giftSettings = giftSettings;
        _giftAttributes = genericAttributeService;
        _giftStoreContext = storeContext;
    }

    private HashSet<int>? _giftProductIds;

    /// <summary>Řádek je dárek: produkt je v některé úrovni a řádek nese značku pluginu.</summary>
    protected virtual async Task<bool> IsGiftLineAsync(ShoppingCartItem sci)
    {
        //2.3.1: bez automatické správy košíku (AutoAddToCart) dárek zvýhodněnou cenu nemá,
        //nikdo by nehlídal nárok ani množství
        if (sci == null || sci.Id <= 0 || !_giftSettings.Enabled || !_giftSettings.AutoAddToCart)
            return false;
        _giftProductIds ??= FreeGiftService.GetAllGiftProductIds(_giftSettings);
        if (!_giftProductIds.Contains(sci.ProductId))
            return false;
        if (await _giftAttributes.GetAttributeAsync<bool>(sci, FreeGiftService.GIFT_ATTR_KEY, 0))
            return true;
        // starší značky (do 1.4.2) byly uložené s Id obchodu
        var storeId = sci.StoreId > 0 ? sci.StoreId : (await _giftStoreContext.GetCurrentStoreAsync()).Id;
        return await _giftAttributes.GetAttributeAsync<bool>(sci, FreeGiftService.GIFT_ATTR_KEY, storeId);
    }

    public override async Task<(decimal unitPrice, decimal discountAmount, List<Discount> appliedDiscounts)> GetUnitPriceAsync(
        ShoppingCartItem shoppingCartItem, bool includeDiscounts)
    {
        var result = await base.GetUnitPriceAsync(shoppingCartItem, includeDiscounts);
        if (!includeDiscounts || !await IsGiftLineAsync(shoppingCartItem))
            return result;

        var (regular, _, _) = await base.GetUnitPriceAsync(shoppingCartItem, false);
        var giftPrice = Math.Max(0m, _giftSettings.GiftPrice);
        if (regular <= giftPrice)
            return result;

        return (giftPrice, regular - giftPrice, new List<Discount>());
    }

    public override async Task<(decimal subTotal, decimal discountAmount, List<Discount> appliedDiscounts, int? maximumDiscountQty)> GetSubTotalAsync(
        ShoppingCartItem shoppingCartItem, bool includeDiscounts)
    {
        var result = await base.GetSubTotalAsync(shoppingCartItem, includeDiscounts);
        if (!includeDiscounts || !await IsGiftLineAsync(shoppingCartItem))
            return result;

        //2.3.1: zvýhodněná cena platí jen pro jeden kus dárku, další kusy stojí běžnou cenu
        //(dřív šlo např. při chybě synchronizace dát do košíku 50 dárků za 50 Kč)
        var (regular, _, _) = await base.GetUnitPriceAsync(shoppingCartItem, false);
        var (unitPrice, unitDiscount, _) = await GetUnitPriceAsync(shoppingCartItem, true);
        var qty = shoppingCartItem.Quantity;
        var zvyhodnene = Math.Min(qty, FreeGiftService.GIFT_QUANTITY);
        var subTotal = unitPrice * zvyhodnene + regular * (qty - zvyhodnene);
        return (subTotal, unitDiscount * zvyhodnene, new List<Discount>(), null);
    }
}
