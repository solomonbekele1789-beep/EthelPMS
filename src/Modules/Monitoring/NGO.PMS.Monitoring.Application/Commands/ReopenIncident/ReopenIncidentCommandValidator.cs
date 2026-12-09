using FluentValidation;

namespace NGO.PMS.Monitoring.Application.Commands.ReopenIncident;

public sealed class ReopenIncidentCommandValidator : AbstractValidator<ReopenIncidentCommand>
{
    public ReopenIncidentCommandValidator()
    {
        RuleFor(x => x.IncidentId).NotEmpty();
    }
}
