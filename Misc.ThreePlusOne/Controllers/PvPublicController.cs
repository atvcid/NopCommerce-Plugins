using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Misc.ThreePlusOne.Services;
using Nop.Services.Common;
using Nop.Services.Orders;

namespace Nop.Plugin.Misc.ThreePlusOne.Controllers;

/// <summary>
/// 2.9.0: PV body košíku z pluginu Hierix pro šablonu Fermatigo. Hierix je ukládá k zákazníkovi
/// (GenericAttribute Customer). 2.9.1: PV.Total je už po odečtu kusů zdarma z akce 3+1 (PV.Free je jen
/// informace, kolik PV za kusy zdarma odpadlo), PV body objednávky = PV.Total. Šablona je nepočítá, jen převezme.
/// Košík se po změně počtu kusů aktualizuje bez obnovení stránky, proto ho šablona načítá tudy.
/// </summary>
[Route("plugins/tpo")]
public class PvPublicController : Controller
{
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;
    private readonly IOrderService _orderService;
    private readonly IThreePlusOneService _threePlusOneService;
    private readonly IShoppingCartService _shoppingCartService;

    public PvPublicController(IGenericAttributeService genericAttributeService, IStoreContext storeContext, IWorkContext workContext,
        IOrderService orderService, IThreePlusOneService threePlusOneService, IShoppingCartService shoppingCartService)
    {
        _shoppingCartService = shoppingCartService;
        _genericAttributeService = genericAttributeService;
        _storeContext = storeContext;
        _workContext = workContext;
        _orderService = orderService;
        _threePlusOneService = threePlusOneService;
    }

    /// <summary>Číslo z GenericAttribute (s tečkou i čárkou), null když chybí.</summary>
    public static decimal? Cislo(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        return decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;
    }

    private async Task<decimal?> HodnotaAsync(Customer customer, string key, int storeId)
    {
        var v = Cislo(await _genericAttributeService.GetAttributeAsync<string>(customer, key, storeId));
        if (v == null && storeId != 0)
            v = Cislo(await _genericAttributeService.GetAttributeAsync<string>(customer, key, 0));
        return v;
    }

    /// <summary>
    /// 2.10.4: PV body položek = kusy × PV.Points produktu (bez dárků FmFreeGift) minus PV kusů zdarma z akce 3+1.
    /// Null, když žádná položka PV nemá.
    /// </summary>
    private async Task<decimal?> SpocitatPvAsync(IList<ShoppingCartItem> polozky)
    {
        var pvProduktu = new Dictionary<int, decimal>();
        decimal soucet = 0;
        foreach (var item in polozky)
        {
            if (item.Id > 0 && (await _genericAttributeService.GetAttributeAsync<bool>(item, "FmFreeGift", 0)
                || (item.StoreId > 0 && await _genericAttributeService.GetAttributeAsync<bool>(item, "FmFreeGift", item.StoreId))))
                continue;
            if (!pvProduktu.TryGetValue(item.ProductId, out var pv))
            {
                var attr = (await _genericAttributeService.GetAttributesForEntityAsync(item.ProductId, "Product"))
                    .FirstOrDefault(a => string.Equals(a.Key, "PV.Points", StringComparison.OrdinalIgnoreCase));
                pv = Cislo(attr?.Value) ?? 0;
                pvProduktu[item.ProductId] = pv;
            }
            soucet += pv * item.Quantity;
        }
        if (soucet <= 0)
            return null;

        var akce = await _threePlusOneService.CalculateAsync(polozky);
        foreach (var (productId, kusy) in akce.FreeProductQuantities)
            soucet -= (pvProduktu.TryGetValue(productId, out var pv) ? pv : 0) * kusy;
        return Math.Max(0, soucet);
    }

    /// <summary>
    /// PV body košíku. 2.10.4: PV.Total od Hierixu nezapočítává produkty mimo akci 3+1
    /// (košík 21 + 22 PV, PV.Total 22), proto se PV počítají z košíku. PV.Total jen jako záloha.
    /// </summary>
    [HttpGet("pv")]
    public async Task<IActionResult> Pv()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var total = await HodnotaAsync(customer, "PV.Total", store.Id);
        var free = await HodnotaAsync(customer, "PV.Free", store.Id) ?? 0;
        var kosik = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var vypocet = kosik.Any() ? await SpocitatPvAsync(kosik) : null;
        Response.Headers["Cache-Control"] = "no-store";
        return Json(new
        {
            total,
            free,
            body = vypocet ?? (kosik.Any() ? total : null),
            zdroj = vypocet != null ? "vypocet" : "PV.Total"
        });
    }

    /// <summary>
    /// 2.10.1: PV body hotové objednávky pro detail objednávky (Moje objednávky). Plugin Hierix tam vypisuje
    /// součet PV i s kusy zdarma z akce 3+1. Když Hierix k objednávce uložil PV.Total, vrátí se ten.
    /// Jinak se PV spočítají z položek objednávky: kusy × PV.Points produktu minus PV kusů zdarma z akce 3+1
    /// (stejný výběr nejlevnějších kusů jako v košíku). Jen pro vlastní objednávku přihlášeného zákazníka.
    /// </summary>
    [HttpGet("pv-objednavka/{orderId:int}")]
    public async Task<IActionResult> PvObjednavky(int orderId)
    {
        Response.Headers["Cache-Control"] = "no-store";
        var customer = await _workContext.GetCurrentCustomerAsync();
        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null || order.Deleted || order.CustomerId != customer.Id)
            return Json(new { body = (decimal?)null });

        var items = await _orderService.GetOrderItemsAsync(order.Id);
        var kosik = items.Select(i => new ShoppingCartItem
        {
            CustomerId = order.CustomerId,
            StoreId = order.StoreId,
            ProductId = i.ProductId,
            Quantity = i.Quantity,
            AttributesXml = i.AttributesXml,
            ShoppingCartType = ShoppingCartType.ShoppingCart,
            CreatedOnUtc = order.CreatedOnUtc,
            UpdatedOnUtc = order.CreatedOnUtc
        }).ToList();
        var vypocet = kosik.Any() ? await SpocitatPvAsync(kosik) : null;
        if (vypocet != null)
            return Json(new { body = vypocet, zdroj = "vypocet" });

        //2.10.4: uložené PV.Total od Hierixu jen jako záloha (nezapočítává produkty mimo akci 3+1)
        var ulozeno = Cislo(await _genericAttributeService.GetAttributeAsync<string>(order, "PV.Total", order.StoreId))
                      ?? Cislo(await _genericAttributeService.GetAttributeAsync<string>(order, "PV.Total", 0));
        return Json(new { body = ulozeno, zdroj = "PV.Total" });
    }
}
