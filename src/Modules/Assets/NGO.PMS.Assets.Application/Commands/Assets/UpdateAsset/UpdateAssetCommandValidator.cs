using FluentValidation;

namespace NGO.PMS.Assets.Application.Commands.Assets.UpdateAsset;

public sealed class UpdateAssetCommandValidator : AbstractValidator<UpdateAssetCommand>
{
    public UpdateAssetCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.SerialNumber).MaximumLength(100);
        RuleFor(x => x.ModelNumber).MaximumLength(100);
    }
}
