using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Fermatigo.DealsCarousel.Models;

public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Fermatigo.DealsCarousel.Enabled")]
    public bool Enabled { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.DealsCarousel.Title")]
    public string? Title { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.DealsCarousel.CategoryId")]
    public int CategoryId { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.DealsCarousel.MaxProducts")]
    public int MaxProducts { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.DealsCarousel.WidgetZone")]
    public string? WidgetZone { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.DealsCarousel.ShowPv")]
    public bool ShowPv { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.DealsCarousel.Layout")]
    public string? Layout { get; set; }

    public IList<SelectListItem> AvailableLayouts { get; set; } = new List<SelectListItem>();

    public IList<SelectListItem> AvailableCategories { get; set; } = new List<SelectListItem>();

    public IList<SelectListItem> AvailableZones { get; set; } = new List<SelectListItem>();
}
