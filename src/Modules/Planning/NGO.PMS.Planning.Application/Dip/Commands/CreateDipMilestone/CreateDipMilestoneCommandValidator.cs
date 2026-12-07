using FluentValidation;

namespace NGO.PMS.Planning.Application.Dip.Commands.CreateDipMilestone;

public sealed class CreateDipMilestoneCommandValidator : AbstractValidator<CreateDipMilestoneCommand>
{
    public CreateDipMilestoneCommandValidator()
    {
        RuleFor(x => x.DipItemId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.DueDate).NotEmpty();
    }
}
