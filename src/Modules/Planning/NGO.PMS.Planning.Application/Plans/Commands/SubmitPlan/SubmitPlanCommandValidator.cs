using FluentValidation;

namespace NGO.PMS.Planning.Application.Plans.Commands.SubmitPlan;

public sealed class SubmitPlanCommandValidator : AbstractValidator<SubmitPlanCommand>
{
    public SubmitPlanCommandValidator()
    {
        RuleFor(x => x.PlanEntryId).NotEmpty();
    }
}
