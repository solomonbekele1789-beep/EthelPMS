using FluentValidation;

namespace NGO.PMS.Assets.Application.Commands.Maintenance.CompleteMaintenance;

public sealed class CompleteMaintenanceCommandValidator : AbstractValidator<CompleteMaintenanceCommand>
{
    public CompleteMaintenanceCommandValidator()
    {
        RuleFor(x => x.MaintenanceId).NotEmpty();
        RuleFor(x => x.CompletedDate).NotEmpty();
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0).When(x => x.Cost.HasValue);
        RuleFor(x => x.PerformedBy).MaximumLength(300);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
