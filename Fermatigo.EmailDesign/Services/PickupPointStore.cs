using System.Text.Json;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Services.Common;

namespace Fermatigo.EmailDesign.Services;

/// <summary>
/// 2.1.0: vybrané výdejní místo nebo box (GLS ParcelShop, Zásilkovna). Pluginy dopravců ho drží jen
/// ve svém widgetu v pokladně a k objednávce ho neuloží. Šablona Fermatigo ho při výběru pošle sem
/// (atribut zákazníka), po dokončení objednávky se přesune k objednávce a do poznámky objednávky.
/// E-maily ho vypíšou pod „Způsob dodání“.
/// </summary>
public class PickupPoint
{
    public string Metoda { get; set; } = string.Empty;
    public string Nazev { get; set; } = string.Empty;
    public string Kod { get; set; } = string.Empty;

    /// <summary>Text pro e-mail a poznámku: „Název (kód)“, kód jen když už není v názvu.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Text => string.IsNullOrEmpty(Kod) || Nazev.Contains(Kod, StringComparison.OrdinalIgnoreCase)
        ? Nazev
        : $"{Nazev} ({Kod})";
}

public class PickupPointStore
{
    public const string Key = "Fermatigo.PickupPoint";
    private const int MaxNazev = 300;
    private const int MaxOstatni = 120;

    private readonly IGenericAttributeService _genericAttributeService;

    public PickupPointStore(IGenericAttributeService genericAttributeService)
    {
        _genericAttributeService = genericAttributeService;
    }

    private static string Orez(string? s, int max)
    {
        s = string.Join(' ', (s ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return s.Length > max ? s[..max] : s;
    }

    public static PickupPoint? Vytvor(string? metoda, string? nazev, string? kod)
    {
        var p = new PickupPoint { Metoda = Orez(metoda, MaxOstatni), Nazev = Orez(nazev, MaxNazev), Kod = Orez(kod, MaxOstatni) };
        return string.IsNullOrEmpty(p.Nazev) ? null : p;
    }

    private static PickupPoint? Nacti(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try { return JsonSerializer.Deserialize<PickupPoint>(json); }
        catch (JsonException) { return null; }
    }

    public Task UlozZakaznikoviAsync(Customer customer, PickupPoint? point, int storeId) =>
        _genericAttributeService.SaveAttributeAsync(customer, Key, point == null ? null : JsonSerializer.Serialize(point), storeId);

    public async Task<PickupPoint?> ZakaznikAsync(Customer customer, int storeId) =>
        Nacti(await _genericAttributeService.GetAttributeAsync<string>(customer, Key, storeId));

    public Task UlozObjednavceAsync(Order order, PickupPoint point) =>
        _genericAttributeService.SaveAttributeAsync(order, Key, JsonSerializer.Serialize(point));

    public async Task<PickupPoint?> ObjednavkaAsync(Order order) =>
        Nacti(await _genericAttributeService.GetAttributeAsync<string>(order, Key));

    /// <summary>Místo patří k objednávce jen u stejného způsobu dodání (zákazník mohl přepnout na adresu).</summary>
    public static bool PatriK(PickupPoint point, Order order) =>
        !order.PickupInStore
        && !string.IsNullOrEmpty(order.ShippingMethod)
        && (string.IsNullOrEmpty(point.Metoda) || string.Equals(point.Metoda.Trim(), order.ShippingMethod.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Místo pro e-mail: uložené u objednávky, jinak (při odeslání e-mailu „Objednávka přijata“) ze zákazníka.</summary>
    public async Task<PickupPoint?> ProObjednavkuAsync(Order order, Customer? customer)
    {
        var p = await ObjednavkaAsync(order);
        if (p != null)
            return p;
        if (customer == null)
            return null;
        p = await ZakaznikAsync(customer, order.StoreId);
        return p != null && PatriK(p, order) ? p : null;
    }

    public static string Popisek(string? kodJazyka) => (kodJazyka ?? "cs").ToLowerInvariant() switch
    {
        "sk" => "Výdajné miesto",
        "pl" => "Punkt odbioru",
        "de" => "Abholstelle",
        "en" => "Pickup point",
        "ru" => "Пункт выдачи",
        "lt" => "Atsiėmimo vieta",
        "it" => "Punto di ritiro",
        "ro" => "Punct de ridicare",
        "hu" => "Átvételi pont",
        "fr" => "Point relais",
        "es" => "Punto de recogida",
        _ => "Výdejní místo"
    };
}
