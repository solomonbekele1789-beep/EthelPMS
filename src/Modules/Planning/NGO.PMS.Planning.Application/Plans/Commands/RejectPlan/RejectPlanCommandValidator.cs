using FluentValidation;

namespace NGO.PMS.Planning.Application.Plans.Commands.RejectPlan;

public sealed class RejectPlanCommandValidator : AbstractValidator<RejectPlanCommand>
{
    public RejectPlanCommandValidator()
    {
        RuleFor(x => x.PlanEntryId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
