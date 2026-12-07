using FluentValidation;

namespace NGO.PMS.Planning.Application.Plans.Commands.UpdatePlanEntry;

public sealed class UpdatePlanEntryCommandValidator : AbstractValidator<UpdatePlanEntryCommand>
{
    public UpdatePlanEntryCommandValidator()
    {
        RuleFor(x => x.PlanEntryId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.PlannedStartDate).NotEmpty();
        RuleFor(x => x.PlannedEndDate)
            .NotEmpty()
            .GreaterThan(x => x.PlannedStartDate)
            .WithMessage("End date must be after start date.");
        RuleFor(x => x.PlannedBudget).GreaterThanOrEqualTo(0);
    }
}
