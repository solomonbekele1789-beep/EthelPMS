using FluentValidation;

namespace NGO.PMS.Dashboards.Application.Commands.AddWidget;

public sealed class AddWidgetCommandValidator : AbstractValidator<AddWidgetCommand>
{
    public AddWidgetCommandValidator()
    {
        RuleFor(x => x.DashboardConfigId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.DataSourceModule).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Position).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Width).InclusiveBetween(1, 12);
        RuleFor(x => x.Height).GreaterThan(0);
    }
}
