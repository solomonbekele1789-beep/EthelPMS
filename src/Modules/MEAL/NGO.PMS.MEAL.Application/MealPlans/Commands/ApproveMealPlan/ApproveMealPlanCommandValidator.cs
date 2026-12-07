using FluentValidation;

namespace NGO.PMS.MEAL.Application.MealPlans.Commands.ApproveMealPlan;

public sealed class ApproveMealPlanCommandValidator : AbstractValidator<ApproveMealPlanCommand>
{
    public ApproveMealPlanCommandValidator()
    {
        RuleFor(x => x.MealPlanId).NotEmpty();
    }
}
