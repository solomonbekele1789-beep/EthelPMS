using FluentValidation;

namespace NGO.PMS.MEAL.Application.Evaluations.Commands.VerifyFinding;

public sealed class VerifyFindingCommandValidator : AbstractValidator<VerifyFindingCommand>
{
    public VerifyFindingCommandValidator()
    {
        RuleFor(x => x.FindingId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
