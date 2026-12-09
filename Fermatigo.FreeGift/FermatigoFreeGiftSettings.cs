using Nop.Core.Configuration;

namespace Fermatigo.FreeGift;

public class FermatigoFreeGiftSettings : ISettings
{
    /// <summary>
    /// Master enable/disable switch. When false, the /status endpoint returns Enabled=false
    /// and the frontend widget hides itself everywhere.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Automaticky vložit dárek do košíku po dosažení úrovně.
    /// Při vypnutí plugin úroveň jen hlásí přes API a košík nemění.
    /// </summary>
    public bool AutoAddToCart { get; set; } = false;

    /// <summary>
    /// Výchozí úrovně — použijí se pro jazyky, které nemají vlastní nastavení.
    /// Formát: [{"Threshold":1500,"ProductId":42,"Label":"Kosmetický vzorek"}, ...]
    /// </summary>
    public string TiersJson { get; set; } = "[]";

    /// <summary>
    /// Úrovně pro jednotlivé jazyky. Mapa: dvoupísmenný kód jazyka → pole úrovní.
    /// Formát: {"sk":[{"Threshold":60,"Currency":"EUR","ProductId":81,"Label":"Pero"}], "pl":[...]}
    /// 2.3.1: bez "Currency" je práh v hlavní měně obchodu.
    ///
    /// Proč per jazyk: jednotlivé trhy mají jinou měnu (prahy v korunách nedávají smysl
    /// pro zlotý) a často i jiný sortiment, tedy jiná ID produktů.
    /// Jazyk bez vlastního záznamu spadne zpět na <see cref="TiersJson"/>.
    /// </summary>
    public string TiersJsonByLanguage { get; set; } = "{}";

    /// <summary>
    /// 2.3.0: cena dárku v košíku za 1 ks v hlavní měně obchodu (výchozí 1 Kč). Dárek může být
    /// běžný produkt s plnou cenou: v košíku stojí tuto částku (v jiné měně přepočtenou kurzem)
    /// a rozdíl proti ceně produktu se ukáže jako sleva („Ušetřili jste“).
    /// </summary>
    public decimal GiftPrice { get; set; } = 1m;
}
