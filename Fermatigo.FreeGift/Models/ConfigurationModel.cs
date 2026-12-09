using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Fermatigo.FreeGift.Models;

/// <summary>
/// Textové vlastnosti jsou záměrně nullable (string?).
///
/// Projekt běží s <Nullable>enable</Nullable> a ASP.NET Core v takovém případě doplní
/// non-nullable řetězcům pravidlo „povinné". Pole s úrovněmi pro jazyk ale zůstává prázdné
/// úmyslně (prázdné = převezmou se výchozí úrovně) — klientská validace by pak odeslání
/// formuláře tiše zablokovala a tlačítka by nedělala nic.
/// </summary>
public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Fermatigo.FreeGift.Enabled")]
    public bool Enabled { get; set; } = true;

    [NopResourceDisplayName("Plugins.Fermatigo.FreeGift.TiersJson")]
    public string? TiersJson { get; set; } = "[]";

    [NopResourceDisplayName("Plugins.Fermatigo.FreeGift.AutoAddToCart")]
    public bool AutoAddToCart { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.FreeGift.GiftPrice")]
    public decimal GiftPrice { get; set; } = 1m;

    /// <summary>Kód hlavní měny obchodu, jen pro popisek u ceny dárku.</summary>
    public string? PrimaryCurrencyCode { get; set; }

    /// <summary>Jeden řádek na jazyk obchodu — vlastní úrovně, nebo prázdno = použije se výchozí.</summary>
    public List<LanguageTiersModel> LanguageTiers { get; set; } = new();

    public record LanguageTiersModel
    {
        public int LanguageId { get; set; }

        /// <summary>Dvoupísmenný kód, pod kterým se nastavení ukládá (cs, sk, de …).</summary>
        public string? Code { get; set; }

        public string? Name { get; set; }

        /// <summary>Prázdné = jazyk převezme výchozí úrovně.</summary>
        public string? TiersJson { get; set; }
    }
}
