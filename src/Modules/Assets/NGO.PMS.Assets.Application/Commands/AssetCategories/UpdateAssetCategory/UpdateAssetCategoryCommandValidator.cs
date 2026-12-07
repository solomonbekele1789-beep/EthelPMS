using FluentValidation;

namespace NGO.PMS.Assets.Application.Commands.AssetCategories.UpdateAssetCategory;

public sealed class UpdateAssetCategoryCommandValidator : AbstractValidator<UpdateAssetCategoryCommand>
{
    public UpdateAssetCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.DefaultUsefulLifeYears).GreaterThan(0);
        RuleFor(x => x.DefaultResidualValuePercent).InclusiveBetween(0, 100);
    }
}
