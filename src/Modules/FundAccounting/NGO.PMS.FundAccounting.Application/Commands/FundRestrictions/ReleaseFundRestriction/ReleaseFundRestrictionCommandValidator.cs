using FluentValidation;

namespace NGO.PMS.FundAccounting.Application.Commands.FundRestrictions.ReleaseFundRestriction;

public sealed class ReleaseFundRestrictionCommandValidator
    : AbstractValidator<ReleaseFundRestrictionCommand>
{
    public ReleaseFundRestrictionCommandValidator()
    {
        RuleFor(x => x.FundRestrictionId)
            .NotEmpty();

        RuleFor(x => x.Amount)
            .GreaterThan(0);
    }
}
