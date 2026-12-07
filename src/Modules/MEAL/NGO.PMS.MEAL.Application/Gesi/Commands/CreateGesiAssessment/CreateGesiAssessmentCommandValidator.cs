using FluentValidation;

namespace NGO.PMS.MEAL.Application.Gesi.Commands.CreateGesiAssessment;

public sealed class CreateGesiAssessmentCommandValidator : AbstractValidator<CreateGesiAssessmentCommand>
{
    public CreateGesiAssessmentCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.GenderMarkerScore).InclusiveBetween(0, 4);
        RuleFor(x => x.AssessmentDate).NotEmpty();
        RuleFor(x => x.Analysis).MaximumLength(5000);
        RuleFor(x => x.Justification).MaximumLength(5000);
    }
}
