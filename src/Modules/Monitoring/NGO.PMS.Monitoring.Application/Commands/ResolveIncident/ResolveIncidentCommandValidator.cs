using FluentValidation;

namespace NGO.PMS.Monitoring.Application.Commands.ResolveIncident;

public sealed class ResolveIncidentCommandValidator : AbstractValidator<ResolveIncidentCommand>
{
    public ResolveIncidentCommandValidator()
    {
        RuleFor(x => x.IncidentId).NotEmpty();
        RuleFor(x => x.ResolutionNote)
            .MaximumLength(2000)
            .When(x => !string.IsNullOrEmpty(x.ResolutionNote));
    }
}
