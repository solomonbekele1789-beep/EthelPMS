using FluentValidation;

namespace NGO.PMS.MEAL.Application.Evaluations.Commands.AddFinding;

public sealed class AddFindingCommandValidator : AbstractValidator<AddFindingCommand>
{
    public AddFindingCommandValidator()
    {
        RuleFor(x => x.EvaluationId).NotEmpty();
        RuleFor(x => x.Finding).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Recommendation).MaximumLength(2000);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
