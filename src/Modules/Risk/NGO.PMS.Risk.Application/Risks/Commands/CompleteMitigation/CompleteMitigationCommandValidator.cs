using FluentValidation;

namespace NGO.PMS.Risk.Application.Risks.Commands.CompleteMitigation;

public sealed class CompleteMitigationCommandValidator : AbstractValidator<CompleteMitigationCommand>
{
    public CompleteMitigationCommandValidator()
    {
        RuleFor(x => x.MitigationId).NotEmpty();
    }
}
