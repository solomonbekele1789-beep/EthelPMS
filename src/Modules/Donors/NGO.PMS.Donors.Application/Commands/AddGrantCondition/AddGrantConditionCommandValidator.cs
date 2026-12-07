using FluentValidation;

namespace NGO.PMS.Donors.Application.Commands.AddGrantCondition;

public sealed class AddGrantConditionCommandValidator : AbstractValidator<AddGrantConditionCommand>
{
    public AddGrantConditionCommandValidator()
    {
        RuleFor(x => x.GrantId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.DueDate).NotEmpty();
    }
}
