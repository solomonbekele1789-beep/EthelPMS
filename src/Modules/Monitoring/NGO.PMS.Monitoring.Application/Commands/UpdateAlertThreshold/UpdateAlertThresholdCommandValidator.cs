using FluentValidation;

namespace NGO.PMS.Monitoring.Application.Commands.UpdateAlertThreshold;

public sealed class UpdateAlertThresholdCommandValidator : AbstractValidator<UpdateAlertThresholdCommand>
{
    public UpdateAlertThresholdCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.WarningThreshold).GreaterThan(0);
        RuleFor(x => x.CriticalThreshold)
            .GreaterThan(0)
            .GreaterThan(x => x.WarningThreshold)
            .WithMessage("CriticalThreshold must be greater than WarningThreshold.");
        RuleFor(x => x.EvaluationWindowMinutes).GreaterThan(0);
        RuleFor(x => x.ConsecutiveBreachesForIncident).GreaterThan(0);
    }
}
