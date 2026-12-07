using FluentValidation;

namespace NGO.PMS.Dashboards.Application.Commands.UpdateDashboard;

public sealed class UpdateDashboardCommandValidator : AbstractValidator<UpdateDashboardCommand>
{
    public UpdateDashboardCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.LayoutJson).MaximumLength(50000);
    }
}
