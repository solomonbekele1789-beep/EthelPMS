using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.ProcurementPlans.SubmitProcurementPlan;

public sealed class SubmitProcurementPlanCommandValidator : AbstractValidator<SubmitProcurementPlanCommand>
{
    public SubmitProcurementPlanCommandValidator()
    {
        RuleFor(x => x.PlanId).NotEmpty();
    }
}
