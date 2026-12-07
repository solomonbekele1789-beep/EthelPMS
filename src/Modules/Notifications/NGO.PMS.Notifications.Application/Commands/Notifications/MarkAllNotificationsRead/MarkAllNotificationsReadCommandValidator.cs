using FluentValidation;

namespace NGO.PMS.Notifications.Application.Commands.Notifications.MarkAllNotificationsRead;

public sealed class MarkAllNotificationsReadCommandValidator : AbstractValidator<MarkAllNotificationsReadCommand>
{
    public MarkAllNotificationsReadCommandValidator()
    {
    }
}
