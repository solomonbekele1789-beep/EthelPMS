using FluentValidation;

namespace NGO.PMS.Assets.Application.Commands.Disposals.CompleteDisposal;

public sealed class CompleteDisposalCommandValidator : AbstractValidator<CompleteDisposalCommand>
{
    public CompleteDisposalCommandValidator()
    {
        RuleFor(x => x.DisposalId).NotEmpty();
        RuleFor(x => x.DisposalValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DisposalDate).NotEmpty();
    }
}
