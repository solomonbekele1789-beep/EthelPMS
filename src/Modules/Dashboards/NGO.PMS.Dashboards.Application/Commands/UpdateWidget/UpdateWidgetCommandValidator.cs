using FluentValidation;

namespace NGO.PMS.Dashboards.Application.Commands.UpdateWidget;

public sealed class UpdateWidgetCommandValidator : AbstractValidator<UpdateWidgetCommand>
{
    public UpdateWidgetCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Position).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Width).InclusiveBetween(1, 12);
        RuleFor(x => x.Height).GreaterThan(0);
    }
}
