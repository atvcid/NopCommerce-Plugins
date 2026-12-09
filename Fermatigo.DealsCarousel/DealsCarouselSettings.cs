using Nop.Core.Configuration;

namespace Fermatigo.DealsCarousel;

public class DealsCarouselSettings : ISettings
{
    public bool Enabled { get; set; } = true;

    public string Title { get; set; } = DealsCarouselDefaults.Title;

    /// <summary>Kategorie, ze které se berou produkty. 0 = blok se nezobrazí.</summary>
    public int CategoryId { get; set; }

    public int MaxProducts { get; set; } = 12;

    /// <summary>Vzhled bloku: bento, coverflow nebo row. Bento při méně než 5 produktech
    /// přejde na 3D karusel, 3D karusel při méně než 3 produktech na řádek.</summary>
    public string Layout { get; set; } = DealsCarouselDefaults.LayoutBento;

    public string WidgetZone { get; set; } = DealsCarouselDefaults.WidgetZone;

    /// <summary>2.1.0: v kartách bloku ukazovat hodnotu PV bodů včetně popisku („Hodnota PV bodů: 22 PV“).
    /// Vypnuto = řádek s PV body se v kartách bloku schová (jinde na webu zůstává).</summary>
    public bool ShowPv { get; set; } = true;
}
