using FluentValidation;

namespace NGO.PMS.FundAccounting.Application.Commands.ChartOfAccounts.UpdateChartOfAccount;

public sealed class UpdateChartOfAccountCommandValidator
    : AbstractValidator<UpdateChartOfAccountCommand>
{
    public UpdateChartOfAccountCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.AccountName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(500);
    }
}
