using FluentValidation;

namespace NGO.PMS.Risk.Application.RiskCategories.Commands.CreateRiskCategory;

public sealed class CreateRiskCategoryCommandValidator : AbstractValidator<CreateRiskCategoryCommand>
{
    public CreateRiskCategoryCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Color).MaximumLength(20);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
