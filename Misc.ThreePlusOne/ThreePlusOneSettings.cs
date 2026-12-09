using Nop.Core.Configuration;
using Nop.Plugin.Misc.ThreePlusOne.Domain;

namespace Nop.Plugin.Misc.ThreePlusOne;

public class ThreePlusOneSettings : ISettings
{
    /// <summary>Akce je aktivní</summary>
    public bool IsEnabled { get; set; }

    /// <summary>ID kategorií zapojených do akce (oddělené čárkou)</summary>
    public string CategoryIds { get; set; } = string.Empty;

    /// <summary>Zahrnout i podkategorie vybraných kategorií</summary>
    public bool IncludeSubCategories { get; set; }

    /// <summary>Kolik kusů je nutné koupit (3 v akci 3+1)</summary>
    public int BuyQuantity { get; set; }

    /// <summary>Kolik kusů zdarma (1 v akci 3+1)</summary>
    public int FreeQuantity { get; set; }

    /// <summary>Maximální počet kusů zdarma na objednávku (0 = bez limitu)</summary>
    public int MaxFreeItemsPerOrder { get; set; }

    /// <summary>Podle jaké ceny se hledá nejlevnější kus</summary>
    public RankingPriceMode RankingPriceMode { get; set; }

    /// <summary>Jaká částka se za kus zdarma odečte</summary>
    public CreditMode CreditMode { get; set; }

    /// <summary>Zobrazit informační box v košíku</summary>
    public bool ShowWidgetInCart { get; set; }

    /// <summary>Widget zóna, ve které se v košíku vykreslí vizuál (různá témata je mají jinde)</summary>
    public string CartWidgetZone { get; set; } = "order_summary_content_before";

    /// <summary>Jemně pulzovat, když má zákazník v košíku zboží z akce a ještě na kus zdarma nedosáhl</summary>
    public bool PulseWhenEligible { get; set; }

    /// <summary>Přepsat v souhrnu košíku řádek dopravy na "Zdarma", když na ni zákazník dosáhl</summary>
    public bool RewriteShippingRow { get; set; }

    /// <summary>Text, který se u dopravy zdarma zobrazí</summary>
    public string FreeShippingLabel { get; set; } = "Zdarma";

    /// <summary>
    /// Vlastní hranice dopravy zdarma (mezisoučet po slevách, s DPH).
    /// 0 = řídit se výhradně nastavením nopu (Shipping settings → Free shipping over X).
    /// </summary>
    public decimal FreeShippingThreshold { get; set; }

    /// <summary>CSS selektor buňky s hodnotou dopravy v souhrnu košíku</summary>
    public string ShippingRowSelector { get; set; } = ".shipping-cost .cart-total-right";

    /// <summary>CSS selektor prvku, vedle kterého se má blok v košíku usadit (prázdné = nechat v zóně)</summary>
    public string PlacementSelector { get; set; } = ".fsp-widget";

    /// <summary>Umístit před nebo za vybraný prvek</summary>
    public string PlacementMode { get; set; } = "before";

    /// <summary>
    /// Když má zákazník nárok, ukázat v banneru název produktu, který je zdarma ("COLAGENFERM 250 g máte zdarma").
    /// Vypnuto = jen obecný text podle FreeTextVariant, bez názvu produktu.
    /// </summary>
    public bool ShowFreeProductName { get; set; } = true;

    /// <summary>Obecný text bez názvu produktu: 0 = "Jeden produkt máte zdarma", 1 = "Získali jste produkt zdarma"</summary>
    public int FreeTextVariant { get; set; }

    /// <summary>
    /// 2.2.0: za kus zdarma nepočítat PV body. Košík pak od součtu PV odečte PV produktu, který akce dala zdarma
    /// (plugin předá stránce, které produkty a kolik kusů jsou zdarma, odečet dělá šablona).
    /// </summary>
    public bool ExcludeFreeItemsFromPv { get; set; }

    /// <summary>
    /// 2.5.0: zkušební (demo) PV body z textových zdrojů Fermatigo.Pv.Demo a Fermatigo.Pv.Demo.&lt;Id produktu&gt;.
    /// Zapnuto (výchozí, jako dosud): šablona Fermatigo je použije, kde plugin s PV body (Hierix) nic nevypíše.
    /// Vypnuto: šablona je ignoruje a PV bere jen z pluginu Hierix (produkt „Hodnota PV bodů: N PV“,
    /// řádek v souhrnu košíku). Nastavení čte šablona (threeplusonesettings.usedemopv).
    /// </summary>
    public bool UseDemoPv { get; set; } = true;

    /// <summary>
    /// 2.8.0: štítek s hodnotou PV bodů vpravo dole na fotce produktu v katalogu (kategorie, vyhledávání,
    /// úvodní stránka, související produkty). Na stránce produktu zůstává kolečko u názvu.
    /// Hodnotu bere šablona z pluginu s PV body (Hierix), případně ze zkušebních PV. Čte šablona
    /// (threeplusonesettings.showpvbadgeincatalog). Výchozí vypnuto.
    /// </summary>
    public bool ShowPvBadgeInCatalog { get; set; }

    /// <summary>
    /// 2.10.2: ignorovat slevu z celé objednávky, kterou přidá jiný plugin s výpočtem objednávky
    /// (Hierix počítá vlastní 3+1), když platí akce 3+1 tohoto pluginu. Jinak by se 3+1 odečetla dvakrát.
    /// Slevy nopCommerce (kupony na celou objednávku) zůstávají.
    /// </summary>
    public bool IgnoreOtherOrderTotalDiscount { get; set; } = true;

    /// <summary>
    /// 2.3.0: při platbě PV body (věrnostními body) musí zákazník vždy doplatit aspoň tuto částku
    /// jinou platební metodou (v hlavní měně obchodu, s DPH). Počet použitých bodů se podle toho omezí.
    /// 0 = bez omezení. Výchozí 100 (Kč).
    /// </summary>
    public decimal MinimumPaymentWithRewardPoints { get; set; } = 100;

    /// <summary>
    /// 2.4.0: minimální doplatek při platbě PV body pro jednotlivé měny, ve tvaru "EUR:4;PLN:20"
    /// (částka v dané měně). Když zákazník nakupuje v měně, která tu není, použije se
    /// MinimumPaymentWithRewardPoints z hlavní měny (přepočtené kurzem).
    /// </summary>
    public string MinimumPaymentByCurrency { get; set; } = string.Empty;

    /// <summary>Zobrazit informační box na detailu produktu ze zapojené kategorie</summary>
    public bool ShowWidgetOnProductPage { get; set; }

    /// <summary>Popisek řádku slevy v souhrnu košíku a na objednávce</summary>
    public string SubTotalDiscountLabel { get; set; } = "Sleva 3+1";

    /// <summary>Vypisovat do HTML zdroje diagnostický komentář (neviditelný pro zákazníka)</summary>
    public bool EmitDiagnostics { get; set; }

    /// <summary>Akcentová barva – splněné kroky, ikona v hlavičce</summary>
    public string AccentColor { get; set; } = "#A6CE38";

    /// <summary>Barva textu a obrysů – hlavní tmavá barva webu</summary>
    public string InkColor { get; set; } = "#001B54";
}
