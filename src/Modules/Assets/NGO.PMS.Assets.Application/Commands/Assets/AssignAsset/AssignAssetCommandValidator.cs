using FluentValidation;

namespace NGO.PMS.Assets.Application.Commands.Assets.AssignAsset;

public sealed class AssignAssetCommandValidator : AbstractValidator<AssignAssetCommand>
{
    public AssignAssetCommandValidator()
    {
        RuleFor(x => x.AssetId).NotEmpty();
        RuleFor(x => x.AssignedToUserId).NotEmpty();
        RuleFor(x => x.AssignedToName).NotEmpty().MaximumLength(300);
        RuleFor(x => x.AssignmentDate).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
