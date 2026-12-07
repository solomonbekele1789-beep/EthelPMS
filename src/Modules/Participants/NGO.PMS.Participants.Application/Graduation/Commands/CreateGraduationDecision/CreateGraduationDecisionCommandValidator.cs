using FluentValidation;

namespace NGO.PMS.Participants.Application.Graduation.Commands.CreateGraduationDecision;

public sealed class CreateGraduationDecisionCommandValidator : AbstractValidator<CreateGraduationDecisionCommand>
{
    public CreateGraduationDecisionCommandValidator()
    {
        RuleFor(x => x.ParticipantId).NotEmpty();
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
