using FluentValidation;

namespace NGO.PMS.Planning.Application.Dip.Commands.UpdateDipItem;

public sealed class UpdateDipItemCommandValidator : AbstractValidator<UpdateDipItemCommand>
{
    public UpdateDipItemCommandValidator()
    {
        RuleFor(x => x.DipItemId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.PlannedStartDate).NotEmpty();
        RuleFor(x => x.PlannedEndDate)
            .NotEmpty()
            .GreaterThan(x => x.PlannedStartDate)
            .WithMessage("End date must be after start date.");
        RuleFor(x => x.BudgetAllocated).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
