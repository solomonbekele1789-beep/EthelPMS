using FluentValidation;

namespace NGO.PMS.Risk.Application.Risks.Commands.ReassessRisk;

public sealed class ReassessRiskCommandValidator : AbstractValidator<ReassessRiskCommand>
{
    public ReassessRiskCommandValidator()
    {
        RuleFor(x => x.RiskId).NotEmpty();
    }
}
