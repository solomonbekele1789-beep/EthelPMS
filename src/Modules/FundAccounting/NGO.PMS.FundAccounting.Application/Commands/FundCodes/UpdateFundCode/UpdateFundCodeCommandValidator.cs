using FluentValidation;

namespace NGO.PMS.FundAccounting.Application.Commands.FundCodes.UpdateFundCode;

public sealed class UpdateFundCodeCommandValidator
    : AbstractValidator<UpdateFundCodeCommand>
{
    public UpdateFundCodeCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(500);
    }
}
