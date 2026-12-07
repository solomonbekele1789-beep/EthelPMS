using FluentValidation;

namespace NGO.PMS.Assets.Application.Commands.Maintenance.ScheduleMaintenance;

public sealed class ScheduleMaintenanceCommandValidator : AbstractValidator<ScheduleMaintenanceCommand>
{
    public ScheduleMaintenanceCommandValidator()
    {
        RuleFor(x => x.AssetId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.ScheduledDate).NotEmpty();
    }
}
