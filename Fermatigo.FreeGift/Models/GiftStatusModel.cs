namespace Fermatigo.FreeGift.Models;

public class GiftStatusModel
{
    public bool Enabled { get; set; } = true;
    public decimal Subtotal { get; set; }

    /// <summary>Kód měny zákazníka (např. CZK, EUR) — podle jeho zvolené měny, ne napevno.</summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>Mezisoučet naformátovaný serverem podle měny a jazyka zákazníka.</summary>
    public string SubtotalFormatted { get; set; } = string.Empty;

    /// <summary>Dvoupísmenný kód jazyka zákazníka (cs, sk, de …).</summary>
    public string LanguageCode { get; set; } = string.Empty;

    /// <summary>
    /// Všechny nakonfigurované úrovně pro jazyk zákazníka, i s naformátovanými částkami.
    /// Frontend si díky tomu vystačí s jediným voláním.
    /// </summary>
    public List<GiftInfo> Tiers { get; set; } = new();

    public GiftInfo? Current { get; set; }
    public GiftInfo? Next { get; set; }

    public decimal Missing { get; set; }

    /// <summary>Zbývající částka naformátovaná serverem.</summary>
    public string MissingFormatted { get; set; } = string.Empty;

    public int Percent { get; set; }

    /// <summary>ShoppingCartItem IDs that are auto-added gifts (marked with FmFreeGift attribute).</summary>
    public List<int> GiftCartItemIds { get; set; } = new();

    /// <summary>
    /// ID VŠECH řádků v košíku (dárky i běžné zboží). Frontend je porovnává s DOM, aby poznal,
    /// že se vykreslený košík rozešel se skutečností — a to v obou směrech (přidání i odebrání dárku).
    /// </summary>
    public List<int> CartItemIds { get; set; } = new();

    /// <summary>Warnings from the last AddToCart attempt (empty if none / add succeeded).</summary>
    public List<string> AddWarnings { get; set; } = new();

    /// <summary>
    /// Texty pro frontend, přeložené do jazyka zákazníka. Skript nemá žádné texty natvrdo —
    /// vykresluje jen to, co dostane odsud. Upravit se dají v Administraci → Jazyky → Textové zdroje.
    /// </summary>
    public TextsModel Texts { get; set; } = new();

    public class GiftInfo
    {
        public decimal Threshold { get; set; }

        /// <summary>Práh naformátovaný serverem podle měny a jazyka zákazníka.</summary>
        public string ThresholdFormatted { get; set; } = string.Empty;

        public int ProductId { get; set; }
        public string Label { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
    }

    public class TextsModel
    {
        /// <summary>Nadpis banneru.</summary>
        public string BannerTitle { get; set; } = string.Empty;

        /// <summary>Zbývá {0} do dárku {1} — {0} částka, {1} název dárku.</summary>
        public string Missing { get; set; } = string.Empty;

        /// <summary>Zákazník dosáhl nejvyšší úrovně — {0} název dárku.</summary>
        public string HighestReached { get; set; } = string.Empty;

        /// <summary>Košík je zatím pod první úrovní.</summary>
        public string AddProducts { get; set; } = string.Empty;

        /// <summary>Odznak u dárkové položky v košíku.</summary>
        public string GiftBadge { get; set; } = string.Empty;
    }
}
