using Nop.Core.Configuration;

namespace Fermatigo.ProductMarks;

public class ProductMarksSettings : ISettings
{
    /// <summary>Atribut specifikace s piktogramy (vytvoří se při instalaci).</summary>
    public int PictogramAttributeId { get; set; }

    /// <summary>Atribut specifikace se štítky (vytvoří se při instalaci).</summary>
    public int BadgeAttributeId { get; set; }

    /// <summary>Atribut specifikace s podnázvem na kartě produktu (vytvoří se při instalaci a aktualizaci).</summary>
    public int SubtitleAttributeId { get; set; }

    /// <summary>Nahrané ikony piktogramů ve tvaru "idMožnosti:idObrázku;...".</summary>
    public string PictogramPictures { get; set; } = string.Empty;

    /// <summary>Štítek Novinka i u produktů se zaškrtnutým Označit jako nový.</summary>
    public bool NewBadgeFromMarkAsNew { get; set; } = true;

    /// <summary>Štítky také v rohu fotky na detailu produktu.</summary>
    public bool BadgesOnProductDetail { get; set; } = true;

    public Dictionary<int, int> GetPictures()
    {
        var map = new Dictionary<int, int>();
        foreach (var pair in (PictogramPictures ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split(':');
            if (parts.Length == 2 && int.TryParse(parts[0], out var option) && int.TryParse(parts[1], out var picture) && picture > 0)
                map[option] = picture;
        }
        return map;
    }

    public void SetPictures(Dictionary<int, int> map)
        => PictogramPictures = string.Join(';', map.Where(p => p.Value > 0).Select(p => p.Key + ":" + p.Value));
}
