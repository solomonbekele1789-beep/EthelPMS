using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.ProcurementPlans.RejectProcurementPlan;

public sealed class RejectProcurementPlanCommandValidator : AbstractValidator<RejectProcurementPlanCommand>
{
    public RejectProcurementPlanCommandValidator()
    {
        RuleFor(x => x.PlanId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
