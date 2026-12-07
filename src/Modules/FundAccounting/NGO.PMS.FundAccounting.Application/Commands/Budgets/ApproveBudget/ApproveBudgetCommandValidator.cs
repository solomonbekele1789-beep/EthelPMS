using FluentValidation;

namespace NGO.PMS.FundAccounting.Application.Commands.Budgets.ApproveBudget;

public sealed class ApproveBudgetCommandValidator
    : AbstractValidator<ApproveBudgetCommand>
{
    public ApproveBudgetCommandValidator()
    {
        RuleFor(x => x.BudgetId)
            .NotEmpty();
    }
}
