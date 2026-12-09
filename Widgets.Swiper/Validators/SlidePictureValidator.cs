using FluentValidation;
using Nop.Plugin.Widgets.Swiper.Models;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

namespace Nop.Plugin.Widgets.Swiper.Validators;

/// <summary>
/// Represents slide model validator
/// </summary>
public class SlidePictureValidator : BaseNopValidator<SlidePictureModel>
{
    #region Ctor

    public SlidePictureValidator(ILocalizationService localizationService)
    {
        // Fermatigo: stačí hlavní obrázek, nebo jen obrázek pro mobil (snímek jen pro mobil)
        RuleFor(model => model.PictureId)
            .GreaterThan(0)
            .When(model => model.MobilePictureId <= 0)
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.Widgets.Swiper.Picture.Required"));
    }

    #endregion
}
