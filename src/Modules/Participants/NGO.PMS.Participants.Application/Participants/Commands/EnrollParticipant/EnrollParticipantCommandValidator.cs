using FluentValidation;

namespace NGO.PMS.Participants.Application.Participants.Commands.EnrollParticipant;

public sealed class EnrollParticipantCommandValidator : AbstractValidator<EnrollParticipantCommand>
{
    public EnrollParticipantCommandValidator()
    {
        RuleFor(x => x.ParticipantId).NotEmpty();
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.CohortName).MaximumLength(200);
    }
}
