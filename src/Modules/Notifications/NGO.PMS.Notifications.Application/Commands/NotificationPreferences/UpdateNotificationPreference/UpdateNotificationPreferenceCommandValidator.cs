using FluentValidation;

namespace NGO.PMS.Notifications.Application.Commands.NotificationPreferences.UpdateNotificationPreference;

public sealed class UpdateNotificationPreferenceCommandValidator : AbstractValidator<UpdateNotificationPreferenceCommand>
{
    public UpdateNotificationPreferenceCommandValidator()
    {
        RuleFor(x => x.EventType).NotEmpty().MaximumLength(200);
    }
}
