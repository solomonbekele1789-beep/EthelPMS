using FluentValidation;

namespace NGO.PMS.MEAL.Application.Lessons.Commands.CreateLessonLearned;

public sealed class CreateLessonLearnedCommandValidator : AbstractValidator<CreateLessonLearnedCommand>
{
    public CreateLessonLearnedCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(5000);
        RuleFor(x => x.Category).MaximumLength(100);
    }
}
