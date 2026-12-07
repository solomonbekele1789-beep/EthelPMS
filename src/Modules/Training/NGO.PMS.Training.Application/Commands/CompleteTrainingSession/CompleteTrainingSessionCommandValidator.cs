using FluentValidation;

namespace NGO.PMS.Training.Application.Commands.CompleteTrainingSession;

public sealed class CompleteTrainingSessionCommandValidator : AbstractValidator<CompleteTrainingSessionCommand>
{
    public CompleteTrainingSessionCommandValidator()
    {
        RuleFor(x => x.SessionId).NotEmpty();
    }
}
