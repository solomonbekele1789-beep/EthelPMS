using FluentValidation;

namespace NGO.PMS.Risk.Application.Risks.Commands.ResolveRisk;

public sealed class ResolveRiskCommandValidator : AbstractValidator<ResolveRiskCommand>
{
    public ResolveRiskCommandValidator()
    {
        RuleFor(x => x.RiskId).NotEmpty();
    }
}
