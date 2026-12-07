using FluentValidation;

namespace NGO.PMS.FundAccounting.Application.Commands.Budgets.AddBudgetLine;

public sealed class AddBudgetLineCommandValidator
    : AbstractValidator<AddBudgetLineCommand>
{
    public AddBudgetLineCommandValidator()
    {
        RuleFor(x => x.BudgetId)
            .NotEmpty();

        RuleFor(x => x.AccountId)
            .NotEmpty();

        RuleFor(x => x.Description)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(x => x.Q1Amount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Q2Amount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Q3Amount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Q4Amount).GreaterThanOrEqualTo(0);
    }
}
