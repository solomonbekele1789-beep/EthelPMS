using FluentValidation;

namespace NGO.PMS.Planning.Application.Plans.Commands.CreatePlanActivity;

public sealed class CreatePlanActivityCommandValidator : AbstractValidator<CreatePlanActivityCommand>
{
    public CreatePlanActivityCommandValidator()
    {
        RuleFor(x => x.PlanEntryId).NotEmpty();
        RuleFor(x => x.PlannedBudget).GreaterThanOrEqualTo(0);
    }
}
