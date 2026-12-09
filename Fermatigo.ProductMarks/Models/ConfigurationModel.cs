using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Fermatigo.ProductMarks.Models;

/* Textové vlastnosti jsou string?: u nenulovatelného stringu by klientská validace
   tiše zablokovala odeslání formuláře (stejná chyba jako ve vstupenkách 1.0.0). */
public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Fermatigo.ProductMarks.NewBadgeFromMarkAsNew")]
    public bool NewBadgeFromMarkAsNew { get; set; }

    [NopResourceDisplayName("Plugins.Fermatigo.ProductMarks.BadgesOnProductDetail")]
    public bool BadgesOnProductDetail { get; set; }

    public int PictogramAttributeId { get; set; }

    public int BadgeAttributeId { get; set; }

    public IList<PictogramRowModel> Pictograms { get; set; } = new List<PictogramRowModel>();

    public IList<string> Badges { get; set; } = new List<string>();
}

public record PictogramRowModel : BaseNopModel
{
    public int OptionId { get; set; }

    public string? Name { get; set; }

    public string? CurrentIconUrl { get; set; }

    public bool HasDefaultIcon { get; set; }

    [UIHint("Picture")]
    public int PictureId { get; set; }
}
