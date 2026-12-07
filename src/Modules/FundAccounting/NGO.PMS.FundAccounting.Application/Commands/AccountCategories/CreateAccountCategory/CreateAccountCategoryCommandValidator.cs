using FluentValidation;

namespace NGO.PMS.FundAccounting.Application.Commands.AccountCategories.CreateAccountCategory;

public sealed class CreateAccountCategoryCommandValidator
    : AbstractValidator<CreateAccountCategoryCommand>
{
    public CreateAccountCategoryCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(20);

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.SortOrder)
            .GreaterThanOrEqualTo(0);
    }
}
