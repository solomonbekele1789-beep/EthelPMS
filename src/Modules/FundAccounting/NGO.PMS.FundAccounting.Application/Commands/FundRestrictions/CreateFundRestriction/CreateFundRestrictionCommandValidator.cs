using FluentValidation;

namespace NGO.PMS.FundAccounting.Application.Commands.FundRestrictions.CreateFundRestriction;

public sealed class CreateFundRestrictionCommandValidator
    : AbstractValidator<CreateFundRestrictionCommand>
{
    public CreateFundRestrictionCommandValidator()
    {
        RuleFor(x => x.FundCodeId)
            .NotEmpty();

        RuleFor(x => x.Description)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(x => x.OriginalAmount)
            .GreaterThan(0);

        RuleFor(x => x.ConditionDescription)
            .MaximumLength(1000);
    }
}
