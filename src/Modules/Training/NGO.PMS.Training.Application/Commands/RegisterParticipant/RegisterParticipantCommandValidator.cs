using FluentValidation;

namespace NGO.PMS.Training.Application.Commands.RegisterParticipant;

public sealed class RegisterParticipantCommandValidator : AbstractValidator<RegisterParticipantCommand>
{
    public RegisterParticipantCommandValidator()
    {
        RuleFor(x => x.TrainingSessionId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(300);
    }
}
