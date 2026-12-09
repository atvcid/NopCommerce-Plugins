using Nop.Web.Models.Catalog;

namespace Fermatigo.DealsCarousel.Models;

public record PublicInfoModel
{
    public string Title { get; init; } = string.Empty;

    public string Layout { get; init; } = DealsCarouselDefaults.LayoutBento;

    /// <summary>Odkaz na kategorii pro dlaždici „Zobrazit všechny“ v bentu.</summary>
    public string CategoryUrl { get; init; } = string.Empty;

    /// <summary>Ukazovat v kartách hodnotu PV bodů s popiskem.</summary>
    public bool ShowPv { get; init; } = true;

    public IList<ProductOverviewModel> Products { get; init; } = new List<ProductOverviewModel>();
}
