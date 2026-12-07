using FluentValidation;

namespace NGO.PMS.MEAL.Application.MealPlans.Commands.AddMealIndicator;

public sealed class AddMealIndicatorCommandValidator : AbstractValidator<AddMealIndicatorCommand>
{
    public AddMealIndicatorCommandValidator()
    {
        RuleFor(x => x.MealPlanId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(300);
        RuleFor(x => x.BaselineValue).GreaterThanOrEqualTo(0).When(x => x.BaselineValue.HasValue);
        RuleFor(x => x.TargetValue).GreaterThan(0).When(x => x.TargetValue.HasValue);
    }
}
