using FluentValidation;

namespace NGO.PMS.MEAL.Application.MealPlans.Commands.SubmitMealPlan;

public sealed class SubmitMealPlanCommandValidator : AbstractValidator<SubmitMealPlanCommand>
{
    public SubmitMealPlanCommandValidator()
    {
        RuleFor(x => x.MealPlanId).NotEmpty();
    }
}
