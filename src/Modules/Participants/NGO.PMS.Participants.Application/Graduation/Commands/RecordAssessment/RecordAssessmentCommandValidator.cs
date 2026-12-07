using FluentValidation;

namespace NGO.PMS.Participants.Application.Graduation.Commands.RecordAssessment;

public sealed class RecordAssessmentCommandValidator : AbstractValidator<RecordAssessmentCommand>
{
    public RecordAssessmentCommandValidator()
    {
        RuleFor(x => x.ParticipantId).NotEmpty();
        RuleFor(x => x.BenchmarkId).NotEmpty();
        RuleFor(x => x.Score).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
