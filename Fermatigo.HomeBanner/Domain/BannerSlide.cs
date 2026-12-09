namespace Fermatigo.HomeBanner.Domain;

/// <summary>Jeden banner. Ukládá se jako JSON v nastavení pluginu.</summary>
public class BannerSlide
{
    public int Id { get; set; }

    /// <summary>Obrázek pro počítač a tablet (např. 1980 × 459 px).</summary>
    public int PictureId { get; set; }

    /// <summary>Obrázek pro mobil s vlastním rozměrem (0 = mobil ukáže hlavní obrázek).</summary>
    public int MobilePictureId { get; set; }

    /// <summary>Popisek nad ukazatelem průběhu.</summary>
    public string? Title { get; set; }

    public string? AltText { get; set; }

    public string? LinkUrl { get; set; }

    public bool OpenInNewWindow { get; set; }

    /// <summary>0 = všude, 1 = jen počítač a tablet, 2 = jen mobil.</summary>
    public int Device { get; set; }

    /// <summary>0 = všechny jazyky.</summary>
    public int LanguageId { get; set; }

    public bool Published { get; set; } = true;

    public int DisplayOrder { get; set; }
}
