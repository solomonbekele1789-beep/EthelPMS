using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.ProcurementPlans.AddPlanItem;

public sealed class AddPlanItemCommandValidator : AbstractValidator<AddPlanItemCommand>
{
    public AddPlanItemCommandValidator()
    {
        RuleFor(x => x.PlanId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.EstimatedCost).GreaterThan(0);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Unit).MaximumLength(50);
        RuleFor(x => x.PlannedQuarter).InclusiveBetween(1, 4);
    }
}
