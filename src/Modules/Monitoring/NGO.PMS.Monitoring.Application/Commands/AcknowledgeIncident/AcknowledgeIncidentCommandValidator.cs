using FluentValidation;

namespace NGO.PMS.Monitoring.Application.Commands.AcknowledgeIncident;

public sealed class AcknowledgeIncidentCommandValidator : AbstractValidator<AcknowledgeIncidentCommand>
{
    public AcknowledgeIncidentCommandValidator()
    {
        RuleFor(x => x.IncidentId).NotEmpty();
    }
}
