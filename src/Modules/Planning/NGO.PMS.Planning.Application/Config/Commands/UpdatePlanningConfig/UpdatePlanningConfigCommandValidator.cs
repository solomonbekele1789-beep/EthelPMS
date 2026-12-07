using FluentValidation;

namespace NGO.PMS.Planning.Application.Config.Commands.UpdatePlanningConfig;

public sealed class UpdatePlanningConfigCommandValidator : AbstractValidator<UpdatePlanningConfigCommand>
{
    public UpdatePlanningConfigCommandValidator()
    {
        RuleFor(x => x.FiscalYearStartMonth).InclusiveBetween(1, 12);
    }
}
