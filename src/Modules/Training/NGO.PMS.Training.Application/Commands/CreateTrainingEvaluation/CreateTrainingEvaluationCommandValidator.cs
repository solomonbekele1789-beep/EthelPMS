using FluentValidation;

namespace NGO.PMS.Training.Application.Commands.CreateTrainingEvaluation;

public sealed class CreateTrainingEvaluationCommandValidator : AbstractValidator<CreateTrainingEvaluationCommand>
{
    public CreateTrainingEvaluationCommandValidator()
    {
        RuleFor(x => x.TrainingSessionId).NotEmpty();
        RuleFor(x => x.OverallRating).InclusiveBetween(1, 5);
        RuleFor(x => x.EvaluationDate).NotEmpty();
        RuleFor(x => x.Feedback).MaximumLength(5000);
        RuleFor(x => x.Recommendations).MaximumLength(5000);
    }
}
