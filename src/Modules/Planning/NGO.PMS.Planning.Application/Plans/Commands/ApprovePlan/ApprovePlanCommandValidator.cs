using FluentValidation;

namespace NGO.PMS.Planning.Application.Plans.Commands.ApprovePlan;

public sealed class ApprovePlanCommandValidator : AbstractValidator<ApprovePlanCommand>
{
    public ApprovePlanCommandValidator()
    {
        RuleFor(x => x.PlanEntryId).NotEmpty();
    }
}
