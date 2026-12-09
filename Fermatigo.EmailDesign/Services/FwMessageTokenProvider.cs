using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Nop.Core;
using Nop.Core.Domain;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Core.Events;
using Nop.Services.Attributes;
using Nop.Services.Blogs;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.News;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Stores;

namespace Fermatigo.EmailDesign.Services;

/// <summary>
/// Tokeny e-mailů s tabulkou položek ve vzhledu Fermatigo World (%Order.Product(s)% a %Shipment.Product(s)%).
/// Ostatní tokeny zůstávají z nopCommerce beze změny. Součty (mezisoučet, doprava, sleva, DPH, celkem)
/// počítá původní nopCommerce (WriteTotalsAsync), plugin jen mění jejich vzhled.
/// </summary>
public class FwMessageTokenProvider : MessageTokenProvider
{
    private const string Navy = "#001B54";
    private const string Seda = "#6B7280";
    private const string TextBarva = "#4B5563";
    private const string Linka = "#E5E9DD";
    private const string ZelenaTmava = "#5E7A12";
    private const string Sans = "Arial,Helvetica,sans-serif";
    private const string Serif = "Merriweather,Georgia,'Times New Roman',serif";

    private static readonly Regex RadekSouctu = new(
        @"<strong>(?<k>.*?)</strong>\s*</td>\s*<td[^>]*>\s*<strong>(?<v>.*?)</strong>",
        RegexOptions.Singleline | RegexOptions.Compiled);

    public FwMessageTokenProvider(CatalogSettings catalogSettings,
        CurrencySettings currencySettings,
        IActionContextAccessor actionContextAccessor,
        IAddressService addressService,
        IAttributeFormatter<AddressAttribute, AddressAttributeValue> addressAttributeFormatter,
        IAttributeFormatter<CustomerAttribute, CustomerAttributeValue> customerAttributeFormatter,
        IAttributeFormatter<VendorAttribute, VendorAttributeValue> vendorAttributeFormatter,
        IBlogService blogService,
        ICountryService countryService,
        ICurrencyService currencyService,
        ICustomerService customerService,
        IDateTimeHelper dateTimeHelper,
        IEventPublisher eventPublisher,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        IHtmlFormatter htmlFormatter,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILogger logger,
        INewsService newsService,
        IOrderService orderService,
        IPaymentPluginManager paymentPluginManager,
        IPaymentService paymentService,
        IPriceFormatter priceFormatter,
        IProductService productService,
        IRewardPointService rewardPointService,
        IShipmentService shipmentService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        IStoreService storeService,
        IUrlHelperFactory urlHelperFactory,
        IUrlRecordService urlRecordService,
        IWorkContext workContext,
        MessageTemplatesSettings templatesSettings,
        PaymentSettings paymentSettings,
        StoreInformationSettings storeInformationSettings,
        TaxSettings taxSettings,
        PickupPointStore pickupPointStore)
        : base(catalogSettings, currencySettings, actionContextAccessor, addressService, addressAttributeFormatter,
            customerAttributeFormatter, vendorAttributeFormatter, blogService, countryService, currencyService,
            customerService, dateTimeHelper, eventPublisher, genericAttributeService, giftCardService, htmlFormatter,
            languageService, localizationService, logger, newsService, orderService, paymentPluginManager,
            paymentService, priceFormatter, productService, rewardPointService, shipmentService,
            stateProvinceService, storeContext, storeService, urlHelperFactory, urlRecordService, workContext,
            templatesSettings, paymentSettings, storeInformationSettings, taxSettings)
    {
        _pickupPointStore = pickupPointStore;
    }

    private readonly PickupPointStore _pickupPointStore;

    private static string PopisekPv(string? kod) => (kod ?? "cs").ToLowerInvariant() switch
    {
        "sk" => "PV body objednávky",
        "pl" => "Punkty PV zamówienia",
        "de" => "PV-Punkte der Bestellung",
        "en" => "Order PV points",
        "ru" => "PV-баллы заказа",
        "lt" => "Užsakymo PV taškai",
        "it" => "Punti PV dell'ordine",
        "ro" => "Puncte PV ale comenzii",
        "hu" => "A rendelés PV pontjai",
        "fr" => "Points PV de la commande",
        "es" => "Puntos PV del pedido",
        _ => "PV body objednávky"
    };

    private static decimal? Cislo(string? t) =>
        !string.IsNullOrWhiteSpace(t) && decimal.TryParse(t.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;

    /// <summary>
    /// 2.2.0: PV body objednávky z pluginu Hierix od IT: GenericAttribute objednávky PV.Total.
    /// 2.2.1: PV.Total je už po odečtu kusů zdarma z akce 3+1, PV.Free se znovu neodečítá. Když je Hierix k objednávce ještě nezapsal
    /// (e-mail „Objednávka přijata“ vzniká hned při dokončení), vezmou se hodnoty košíku zákazníka. Null = PV nejsou.
    /// </summary>
    private async Task<decimal?> PvObjednavkyAsync(Order order)
    {
        var total = Cislo(await _genericAttributeService.GetAttributeAsync<string>(order, "PV.Total"));
        // košík zákazníka jen u čerstvé objednávky; u pozdějších e-mailů by už mohl patřit k jinému nákupu
        if (total == null && order.CreatedOnUtc > DateTime.UtcNow.AddMinutes(-10))
        {
            var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
            if (customer == null)
                return null;
            async Task<decimal?> zakaznik(string klic) =>
                Cislo(await _genericAttributeService.GetAttributeAsync<string>(customer, klic, order.StoreId))
                ?? Cislo(await _genericAttributeService.GetAttributeAsync<string>(customer, klic, 0));
            total = await zakaznik("PV.Total");
        }
        if (total == null)
            return null;
        var pv = Math.Max(0, total.Value);
        return pv > 0 ? pv : null;
    }

    /// <summary>
    /// 2.1.0: u dopravy do výdejního místa nebo boxu připíše vybrané místo k tokenu %Order.ShippingMethod%
    /// („GLS - Výdejní místa včetně boxů“ a pod tím „Výdejní místo: …“). Šablony se kvůli tomu měnit nemusí.
    /// </summary>
    public override async Task AddOrderTokensAsync(IList<Token> tokens, Order order, int languageId, int vendorId = 0)
    {
        await base.AddOrderTokensAsync(tokens, order, languageId, vendorId);
        try
        {
            var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
            var point = await _pickupPointStore.ProObjednavkuAsync(order, customer);
            if (point == null)
                return;
            var i = tokens.ToList().FindIndex(t => string.Equals(t.Key, "Order.ShippingMethod", StringComparison.OrdinalIgnoreCase));
            if (i < 0)
                return;
            var language = await _languageService.GetLanguageByIdAsync(languageId);
            var metoda = WebUtility.HtmlEncode(order.ShippingMethod ?? string.Empty);
            var popisek = WebUtility.HtmlEncode(PickupPointStore.Popisek(language?.UniqueSeoCode));
            var misto = WebUtility.HtmlEncode(point.Text);
            tokens[i] = new Token("Order.ShippingMethod", $"{metoda}<br>{popisek}: <strong>{misto}</strong>", true);
        }
        catch (Exception ex)
        {
            await _logger.WarningAsync("Fermatigo vzhled e-mailů: výdejní místo do e-mailu nešlo doplnit.", ex);
        }
    }

    private static string Tabulka(string obsah) =>
        $"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\">{obsah}</table>";

    /// <summary>Řádek položky: vlevo název a podrobnosti, vpravo cena (u zásilky prázdné).</summary>
    private static string RadekPolozky(string nazev, IEnumerable<string> podrobnosti, string vpravo)
    {
        var sb = new StringBuilder();
        sb.Append($"<tr><td valign=\"top\" style=\"padding:14px 0;border-bottom:1px solid {Linka};font-family:{Sans};\">");
        sb.Append($"<p style=\"margin:0 0 3px;font-size:15px;line-height:21px;font-weight:bold;color:{Navy};\">{nazev}</p>");
        foreach (var p in podrobnosti.Where(p => !string.IsNullOrWhiteSpace(p)))
            sb.Append($"<p style=\"margin:2px 0 0;font-size:13px;line-height:19px;color:{TextBarva};\">{p}</p>");
        sb.Append("</td>");
        sb.Append($"<td valign=\"top\" align=\"right\" style=\"padding:14px 0 14px 12px;border-bottom:1px solid {Linka};font-family:{Sans};font-size:15px;line-height:21px;font-weight:bold;color:{Navy};white-space:nowrap;\">{vpravo}</td></tr>");
        return sb.ToString();
    }

    /// <summary>Vlastnosti položky („Číslo testu: 12345678“) po řádcích, hodnota tučně.</summary>
    private static IEnumerable<string> Vlastnosti(string? popis)
    {
        if (string.IsNullOrWhiteSpace(popis))
            yield break;
        foreach (var radek in Regex.Split(popis, @"<br\s*/?>", RegexOptions.IgnoreCase))
        {
            var r = radek.Trim();
            if (r.Length == 0)
                continue;
            var i = r.IndexOf(':');
            yield return i > 0 && i < r.Length - 1 && !r[..i].Contains('<')
                ? $"{r[..i]}: <strong style=\"color:{Navy};\">{r[(i + 1)..].Trim()}</strong>"
                : r;
        }
    }

    private static string Odkaz(string url, string text) =>
        $"<a href=\"{url}\" target=\"_blank\" style=\"color:{ZelenaTmava};font-weight:bold;text-decoration:underline;\">{text}</a>";

    private async Task<string> SkuAsync(Product product, string attributesXml, int languageId)
    {
        if (!_catalogSettings.ShowSkuOnProductDetailsPage)
            return string.Empty;
        var sku = await _productService.FormatSkuAsync(product, attributesXml);
        return string.IsNullOrEmpty(sku)
            ? string.Empty
            : string.Format(await _localizationService.GetResourceAsync("Messages.Order.Product(s).SKU", languageId), WebUtility.HtmlEncode(sku));
    }

    private async Task<string> PronajemAsync(Product product, OrderItem orderItem, int languageId)
    {
        if (!product.IsRental)
            return string.Empty;
        var od = orderItem.RentalStartDateUtc.HasValue ? _productService.FormatRentalDate(product, orderItem.RentalStartDateUtc.Value) : string.Empty;
        var @do = orderItem.RentalEndDateUtc.HasValue ? _productService.FormatRentalDate(product, orderItem.RentalEndDateUtc.Value) : string.Empty;
        return string.Format(await _localizationService.GetResourceAsync("Order.Rental.FormattedDate", languageId), od, @do);
    }

    protected override async Task<string> ProductListToHtmlTableAsync(Order order, int languageId, int vendorId)
    {
        var language = await _languageService.GetLanguageByIdAsync(languageId);
        var vcetneDane = order.CustomerTaxDisplayType == TaxDisplayType.IncludingTax;
        var sb = new StringBuilder();

        foreach (var orderItem in await _orderService.GetOrderItemsAsync(order.Id, vendorId: vendorId))
        {
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product == null)
                continue;

            var nazev = WebUtility.HtmlEncode(await _localizationService.GetLocalizedAsync(product, x => x.Name, languageId));

            var jednotka = await _priceFormatter.FormatPriceAsync(
                _currencyService.ConvertCurrency(vcetneDane ? orderItem.UnitPriceInclTax : orderItem.UnitPriceExclTax, order.CurrencyRate),
                true, order.CustomerCurrencyCode, languageId, vcetneDane);
            var celkem = await _priceFormatter.FormatPriceAsync(
                _currencyService.ConvertCurrency(vcetneDane ? orderItem.PriceInclTax : orderItem.PriceExclTax, order.CurrencyRate),
                true, order.CustomerCurrencyCode, languageId, vcetneDane);

            var podrobnosti = new List<string> { $"{orderItem.Quantity} × {jednotka}" };
            podrobnosti.AddRange(Vlastnosti(orderItem.AttributeDescription));
            podrobnosti.Add(await PronajemAsync(product, orderItem, languageId));
            podrobnosti.Add(await SkuAsync(product, orderItem.AttributesXml, languageId));

            if (await _orderService.IsDownloadAllowedAsync(orderItem))
            {
                var url = await RouteUrlAsync(order.StoreId, "GetDownload", new { orderItemId = orderItem.OrderItemGuid });
                podrobnosti.Add(Odkaz(url, await _localizationService.GetResourceAsync("Messages.Order.Product(s).Download", languageId)));
            }
            if (await _orderService.IsLicenseDownloadAllowedAsync(orderItem))
            {
                var url = await RouteUrlAsync(order.StoreId, "GetLicense", new { orderItemId = orderItem.OrderItemGuid });
                podrobnosti.Add(Odkaz(url, await _localizationService.GetResourceAsync("Messages.Order.Product(s).License", languageId)));
            }

            sb.Append(RadekPolozky(nazev, podrobnosti, celkem));
        }

        //součty jen pro zákazníka a obchod, ne pro dodavatele (stejně jako nopCommerce)
        if (vendorId == 0)
        {
            if (!string.IsNullOrEmpty(order.CheckoutAttributeDescription))
                sb.Append($"<tr><td colspan=\"2\" style=\"padding:12px 0 0;font-family:{Sans};font-size:13px;line-height:19px;color:{TextBarva};\">{order.CheckoutAttributeDescription}</td></tr>");

            var puvodni = new StringBuilder();
            await WriteTotalsAsync(order, language, puvodni);
            var radky = RadekSouctu.Matches(puvodni.ToString()).Select(m => (k: m.Groups["k"].Value, v: m.Groups["v"].Value)).ToList();

            decimal? pvObjednavky = null;
            try { pvObjednavky = await PvObjednavkyAsync(order); }
            catch (Exception ex) { await _logger.WarningAsync("Fermatigo vzhled e-mailů: PV body objednávky nešlo načíst.", ex); }

            for (var i = 0; i < radky.Count; i++)
            {
                var (k, v) = radky[i];
                k = k.Trim().TrimEnd(':');
                if (i == radky.Count - 1 && pvObjednavky.HasValue)
                {
                    var pvText = pvObjednavky.Value.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo(language?.LanguageCulture ?? "cs-CZ"));
                    sb.Append($"<tr><td style=\"padding:4px 0 4px;font-family:{Sans};font-size:14px;line-height:20px;font-weight:bold;color:{ZelenaTmava};\">{WebUtility.HtmlEncode(PopisekPv(language?.UniqueSeoCode))}</td>");
                    sb.Append($"<td align=\"right\" style=\"padding:4px 0 4px 12px;font-family:{Sans};font-size:14px;line-height:20px;font-weight:bold;color:{ZelenaTmava};white-space:nowrap;\">{pvText} PV</td></tr>");
                }
                if (i == radky.Count - 1)
                {
                    sb.Append("<tr><td colspan=\"2\" style=\"padding:12px 0 0;\">");
                    sb.Append($"<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"background:{Navy};border-radius:10px;\"><tr>");
                    sb.Append($"<td style=\"padding:14px 18px;font-family:{Sans};font-size:15px;line-height:20px;font-weight:bold;color:#FFFFFF;\">{k}</td>");
                    sb.Append($"<td align=\"right\" style=\"padding:14px 18px;font-family:{Serif};font-size:20px;line-height:24px;font-weight:bold;color:#FFFFFF;white-space:nowrap;\">{v}</td>");
                    sb.Append("</tr></table></td></tr>");
                }
                else
                {
                    var horni = i == 0 ? "14px" : "4px";
                    sb.Append($"<tr><td style=\"padding:{horni} 0 4px;font-family:{Sans};font-size:14px;line-height:20px;color:{TextBarva};\">{k}</td>");
                    sb.Append($"<td align=\"right\" style=\"padding:{horni} 0 4px 12px;font-family:{Sans};font-size:14px;line-height:20px;color:{TextBarva};white-space:nowrap;\">{v}</td></tr>");
                }
            }
        }

        return Tabulka(sb.ToString());
    }

    protected override async Task<string> ProductListToHtmlTableAsync(Shipment shipment, int languageId)
    {
        var sb = new StringBuilder();
        foreach (var si in await _shipmentService.GetShipmentItemsByShipmentIdAsync(shipment.Id))
        {
            var orderItem = await _orderService.GetOrderItemByIdAsync(si.OrderItemId);
            if (orderItem == null)
                continue;
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product == null)
                continue;

            var nazev = WebUtility.HtmlEncode(await _localizationService.GetLocalizedAsync(product, x => x.Name, languageId));
            var podrobnosti = new List<string>();
            podrobnosti.AddRange(Vlastnosti(orderItem.AttributeDescription));
            podrobnosti.Add(await PronajemAsync(product, orderItem, languageId));
            podrobnosti.Add(await SkuAsync(product, orderItem.AttributesXml, languageId));
            sb.Append(RadekPolozky(nazev, podrobnosti, $"{si.Quantity} ×"));
        }
        return Tabulka(sb.ToString());
    }
}
