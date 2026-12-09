using Fermatigo.FreeGift.Services;

namespace Fermatigo.FreeGift.Infrastructure;

/// <summary>
/// Texty banneru pro jednotlivé jazyky.
///
/// Nadpis uvádí cenu dárku. Dárek stojí 1 Kč a do ostatních měn ho nopCommerce přepočítá
/// kurzem z nastavení měn: od 2.1.0 (3. 12. 2026) při kurzu PLN 0,172 a EUR 0,0435 je to
/// 0,17 zł (polština) a 0,04 € (ostatní jazyky kromě češtiny). Při změně kurzu nebo ceny
/// dárku je potřeba nadpisy upravit (Konfigurace → Jazyky → Textové zdroje,
/// klíč Plugins.Fermatigo.FreeGift.Public.BannerTitle) i tady.
/// </summary>
public static class GiftTranslations
{
    /// <summary>Kód jazyka → (klíč textu → překlad).</summary>
    public static readonly Dictionary<string, Dictionary<string, string>> ByLanguage = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cs"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Získejte dárek za 1 Kč",
            [FreeGiftService.TextKeys.Missing]        = "Ještě zbývá {0} pro dárek {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Získali jste nejvyšší dárek {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Přidejte produkty pro první dárek zdarma.",
            [FreeGiftService.TextKeys.GiftBadge]      = "DÁREK",
            [FreeGiftService.TextKeys.NotForSale]     = "Tento produkt je dárek k objednávce. Samostatně ho koupit nejde, do košíku se přidá sám, jakmile na něj získáte nárok."
        },
        ["sk"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Získajte darček za 0,04 €",
            [FreeGiftService.TextKeys.Missing]        = "Ešte zostáva {0} do darčeka {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Získali ste najvyšší darček {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Pridajte produkty a získajte prvý darček.",
            [FreeGiftService.TextKeys.GiftBadge]      = "DARČEK",
            [FreeGiftService.TextKeys.NotForSale]     = "Tento produkt je darček k objednávke. Samostatne ho kúpiť nemožno, do košíka sa pridá sám, keď naň získate nárok."
        },
        ["pl"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Odbierz prezent za 0,17 zł",
            [FreeGiftService.TextKeys.Missing]        = "Brakuje jeszcze {0} do prezentu {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Otrzymujesz najwyższy prezent: {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Dodaj produkty, aby otrzymać pierwszy prezent.",
            [FreeGiftService.TextKeys.GiftBadge]      = "PREZENT",
            [FreeGiftService.TextKeys.NotForSale]     = "Ten produkt jest prezentem do zamówienia. Nie można go kupić osobno, trafi do koszyka automatycznie, gdy uzyskasz do niego prawo."
        },
        ["de"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Sichern Sie sich ein Geschenk für 0,04 €",
            [FreeGiftService.TextKeys.Missing]        = "Noch {0} bis zum Geschenk {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Sie haben die höchste Geschenkstufe erreicht: {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Legen Sie Produkte in den Warenkorb und sichern Sie sich Ihr erstes Geschenk.",
            [FreeGiftService.TextKeys.GiftBadge]      = "GESCHENK",
            [FreeGiftService.TextKeys.NotForSale]     = "Dieses Produkt ist ein Geschenk zur Bestellung. Es kann nicht einzeln gekauft werden und wird automatisch in den Warenkorb gelegt, sobald Sie Anspruch darauf haben."
        },
        ["fr"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Recevez un cadeau pour 0,04 €",
            [FreeGiftService.TextKeys.Missing]        = "Encore {0} pour obtenir le cadeau {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Vous avez obtenu le plus beau cadeau : {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Ajoutez des produits pour obtenir votre premier cadeau.",
            [FreeGiftService.TextKeys.GiftBadge]      = "CADEAU",
            [FreeGiftService.TextKeys.NotForSale]     = "Ce produit est un cadeau offert avec la commande. Il ne peut pas être acheté seul, il est ajouté automatiquement au panier dès que vous y avez droit."
        },
        ["en"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Get a gift for €0.04",
            [FreeGiftService.TextKeys.Missing]        = "{0} more to unlock {1}",
            [FreeGiftService.TextKeys.HighestReached] = "You have unlocked the top gift: {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Add products to unlock your first gift.",
            [FreeGiftService.TextKeys.GiftBadge]      = "GIFT",
            [FreeGiftService.TextKeys.NotForSale]     = "This product is a gift with your order. It cannot be bought on its own and is added to your cart automatically once you qualify."
        },
        ["ro"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Primiți un cadou pentru 0,04 €",
            [FreeGiftService.TextKeys.Missing]        = "Mai sunt {0} până la cadoul {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Ați obținut cel mai valoros cadou: {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Adăugați produse pentru a primi primul cadou.",
            [FreeGiftService.TextKeys.GiftBadge]      = "CADOU",
            [FreeGiftService.TextKeys.NotForSale]     = "Acest produs este un cadou la comandă. Nu poate fi cumpărat separat, se adaugă automat în coș când aveți dreptul la el."
        },
        ["ru"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Получите подарок за 0,04 €",
            [FreeGiftService.TextKeys.Missing]        = "Осталось {0} до подарка {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Вы получили главный подарок: {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Добавьте товары, чтобы получить первый подарок.",
            [FreeGiftService.TextKeys.GiftBadge]      = "ПОДАРОК",
            [FreeGiftService.TextKeys.NotForSale]     = "Этот товар является подарком к заказу. Купить его отдельно нельзя, он добавится в корзину автоматически, как только вы получите на него право."
        },
        ["hu"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Szerezzen ajándékot 0,04 €-ért",
            [FreeGiftService.TextKeys.Missing]        = "Még {0} az ajándékig: {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Megszerezte a legértékesebb ajándékot: {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Tegyen termékeket a kosárba az első ajándékért.",
            [FreeGiftService.TextKeys.GiftBadge]      = "AJÁNDÉK",
            [FreeGiftService.TextKeys.NotForSale]     = "Ez a termék ajándék a rendeléshez. Külön nem vásárolható meg, automatikusan a kosárba kerül, amint jogosulttá válik rá."
        },
        ["it"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Riceva un regalo a soli 0,04 €",
            [FreeGiftService.TextKeys.Missing]        = "Mancano {0} per il regalo {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Ha raggiunto il regalo di livello più alto: {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Aggiunga prodotti per ricevere il primo regalo.",
            [FreeGiftService.TextKeys.GiftBadge]      = "REGALO",
            [FreeGiftService.TextKeys.NotForSale]     = "Questo prodotto è un regalo con l’ordine. Non può essere acquistato separatamente, viene aggiunto automaticamente al carrello quando ne ha diritto."
        },
        ["es"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Consiga un regalo por 0,04 €",
            [FreeGiftService.TextKeys.Missing]        = "Faltan {0} para el regalo {1}",
            [FreeGiftService.TextKeys.HighestReached] = "Ha conseguido el mejor regalo: {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Añada productos para conseguir su primer regalo.",
            [FreeGiftService.TextKeys.GiftBadge]      = "REGALO",
            [FreeGiftService.TextKeys.NotForSale]     = "Este producto es un regalo con su pedido. No se puede comprar por separado, se añade automáticamente al carrito cuando tenga derecho a él."
        },
        ["lt"] = new()
        {
            [FreeGiftService.TextKeys.BannerTitle]    = "Gaukite dovaną už 0,04 €",
            [FreeGiftService.TextKeys.Missing]        = "Iki dovanos {1} dar trūksta {0}",
            [FreeGiftService.TextKeys.HighestReached] = "Pasiekėte didžiausią dovaną: {0}",
            [FreeGiftService.TextKeys.AddProducts]    = "Įdėkite produktų į krepšelį ir gaukite pirmąją dovaną.",
            [FreeGiftService.TextKeys.GiftBadge]      = "DOVANA",
            [FreeGiftService.TextKeys.NotForSale]     = "Šis produktas yra dovana prie užsakymo. Atskirai jo nusipirkti negalima, jis bus automatiškai įdėtas į krepšelį, kai įgysite teisę jį gauti."
        }
    };

    /// <summary>Texty pro daný jazyk; neznámý jazyk dostane angličtinu.</summary>
    public static Dictionary<string, string> For(string languageCode)
        => ByLanguage.TryGetValue(languageCode ?? string.Empty, out var t) ? t : ByLanguage["en"];
}
