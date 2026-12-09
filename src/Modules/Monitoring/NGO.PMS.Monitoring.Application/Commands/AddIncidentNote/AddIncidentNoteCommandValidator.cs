using FluentValidation;

namespace NGO.PMS.Monitoring.Application.Commands.AddIncidentNote;

public sealed class AddIncidentNoteCommandValidator : AbstractValidator<AddIncidentNoteCommand>
{
    public AddIncidentNoteCommandValidator()
    {
        RuleFor(x => x.IncidentId).NotEmpty();
        RuleFor(x => x.Content).NotEmpty().MaximumLength(2000);
    }
}
