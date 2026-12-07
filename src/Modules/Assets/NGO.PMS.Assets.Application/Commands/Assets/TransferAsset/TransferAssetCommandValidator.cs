using FluentValidation;

namespace NGO.PMS.Assets.Application.Commands.Assets.TransferAsset;

public sealed class TransferAssetCommandValidator : AbstractValidator<TransferAssetCommand>
{
    public TransferAssetCommandValidator()
    {
        RuleFor(x => x.AssetId).NotEmpty();
        RuleFor(x => x.ToLocation).NotEmpty().MaximumLength(300);
        RuleFor(x => x.TransferDate).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.ApprovedBy).NotEmpty().MaximumLength(300);
    }
}
