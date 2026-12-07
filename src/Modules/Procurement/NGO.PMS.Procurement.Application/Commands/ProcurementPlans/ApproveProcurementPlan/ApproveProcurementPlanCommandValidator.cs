using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.ProcurementPlans.ApproveProcurementPlan;

public sealed class ApproveProcurementPlanCommandValidator : AbstractValidator<ApproveProcurementPlanCommand>
{
    public ApproveProcurementPlanCommandValidator()
    {
        RuleFor(x => x.PlanId).NotEmpty();
    }
}
