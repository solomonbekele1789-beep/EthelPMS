using FluentValidation;

namespace NGO.PMS.Donors.Application.Commands.MarkConditionMet;

public sealed class MarkConditionMetCommandValidator : AbstractValidator<MarkConditionMetCommand>
{
    public MarkConditionMetCommandValidator()
    {
        RuleFor(x => x.ConditionId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
