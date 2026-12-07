using FluentValidation;

namespace NGO.PMS.Projects.Application.ResultsFramework.Commands.DeleteOutcome;

public sealed class DeleteOutcomeCommandValidator : AbstractValidator<DeleteOutcomeCommand>
{
    public DeleteOutcomeCommandValidator()
    {
        RuleFor(x => x.OutcomeId).NotEmpty();
    }
}
