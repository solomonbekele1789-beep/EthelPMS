using FluentValidation;

namespace NGO.PMS.Assets.Application.Commands.Assets.CalculateDepreciation;

public sealed class CalculateDepreciationCommandValidator : AbstractValidator<CalculateDepreciationCommand>
{
    public CalculateDepreciationCommandValidator()
    {
        RuleFor(x => x.AssetId).NotEmpty();
        RuleFor(x => x.AsOfDate).NotEmpty();
    }
}
