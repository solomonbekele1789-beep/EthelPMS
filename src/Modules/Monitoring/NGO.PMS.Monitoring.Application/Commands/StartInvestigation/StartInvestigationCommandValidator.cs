using FluentValidation;

namespace NGO.PMS.Monitoring.Application.Commands.StartInvestigation;

public sealed class StartInvestigationCommandValidator : AbstractValidator<StartInvestigationCommand>
{
    public StartInvestigationCommandValidator()
    {
        RuleFor(x => x.IncidentId).NotEmpty();
    }
}
