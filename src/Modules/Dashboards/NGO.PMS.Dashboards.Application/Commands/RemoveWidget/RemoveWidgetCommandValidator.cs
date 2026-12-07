using FluentValidation;

namespace NGO.PMS.Dashboards.Application.Commands.RemoveWidget;

public sealed class RemoveWidgetCommandValidator : AbstractValidator<RemoveWidgetCommand>
{
    public RemoveWidgetCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
