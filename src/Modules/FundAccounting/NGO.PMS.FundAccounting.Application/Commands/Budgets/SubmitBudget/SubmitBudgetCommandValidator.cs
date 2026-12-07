using FluentValidation;

namespace NGO.PMS.FundAccounting.Application.Commands.Budgets.SubmitBudget;

public sealed class SubmitBudgetCommandValidator
    : AbstractValidator<SubmitBudgetCommand>
{
    public SubmitBudgetCommandValidator()
    {
        RuleFor(x => x.BudgetId)
            .NotEmpty();
    }
}
