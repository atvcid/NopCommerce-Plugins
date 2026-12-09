namespace Fermatigo.ProductMarks.Models;

public record MarkItem
{
    public string Name { get; init; } = string.Empty;

    public string Slug { get; init; } = string.Empty;

    public string IconUrl { get; init; } = string.Empty;
}

public record PictogramsModel
{
    /// <summary>Popisek seznamu pro čtečky obrazovky v jazyce návštěvníka.</summary>
    public string Label { get; init; } = string.Empty;

    public IList<MarkItem> Items { get; init; } = new List<MarkItem>();
}

public record BadgesModel
{
    /// <summary>"box" na kartě produktu, "detail" na fotce v detailu produktu.</summary>
    public string Place { get; init; } = "box";

    public IList<MarkItem> Items { get; init; } = new List<MarkItem>();

    /// <summary>Druhý řádek pod názvem na kartě (jen Place = "box"); šablona ho přesune pod název.</summary>
    public string Subtitle { get; init; } = string.Empty;
}
