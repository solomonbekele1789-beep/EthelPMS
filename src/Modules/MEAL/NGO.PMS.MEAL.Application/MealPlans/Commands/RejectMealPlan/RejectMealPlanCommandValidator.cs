using FluentValidation;

namespace NGO.PMS.MEAL.Application.MealPlans.Commands.RejectMealPlan;

public sealed class RejectMealPlanCommandValidator : AbstractValidator<RejectMealPlanCommand>
{
    public RejectMealPlanCommandValidator()
    {
        RuleFor(x => x.MealPlanId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
