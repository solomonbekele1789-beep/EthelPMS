using FluentValidation;

namespace NGO.PMS.MEAL.Application.Evaluations.Commands.CompleteEvaluation;

public sealed class CompleteEvaluationCommandValidator : AbstractValidator<CompleteEvaluationCommand>
{
    public CompleteEvaluationCommandValidator()
    {
        RuleFor(x => x.EvaluationId).NotEmpty();
        RuleFor(x => x.ActualEndDate).NotEmpty();
    }
}
