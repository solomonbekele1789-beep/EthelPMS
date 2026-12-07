using FluentValidation;

namespace NGO.PMS.MEAL.Application.Evaluations.Commands.RespondToFinding;

public sealed class RespondToFindingCommandValidator : AbstractValidator<RespondToFindingCommand>
{
    public RespondToFindingCommandValidator()
    {
        RuleFor(x => x.FindingId).NotEmpty();
        RuleFor(x => x.Response).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.ResponsibleUserId).NotEmpty();
    }
}
