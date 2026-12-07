using FluentValidation;

namespace NGO.PMS.MEAL.Application.MealPlans.Commands.UpdateMealPlanSection;

public sealed class UpdateMealPlanSectionCommandValidator : AbstractValidator<UpdateMealPlanSectionCommand>
{
    public UpdateMealPlanSectionCommandValidator()
    {
        RuleFor(x => x.MealPlanId).NotEmpty();
        RuleFor(x => x.SectionNumber).GreaterThan(0);
        RuleFor(x => x.Content).MaximumLength(10000);
    }
}
