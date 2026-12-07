using FluentValidation;

namespace NGO.PMS.Risk.Application.Risks.Commands.RecordRiskAssessment;

public sealed class RecordRiskAssessmentCommandValidator : AbstractValidator<RecordRiskAssessmentCommand>
{
    public RecordRiskAssessmentCommandValidator()
    {
        RuleFor(x => x.RiskId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.Source).MaximumLength(500);
    }
}
