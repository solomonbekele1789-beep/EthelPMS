using FluentValidation;

namespace NGO.PMS.Notifications.Application.Commands.NotificationTemplates.UpdateNotificationTemplate;

public sealed class UpdateNotificationTemplateCommandValidator : AbstractValidator<UpdateNotificationTemplateCommand>
{
    public UpdateNotificationTemplateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.TitleTemplateEn).NotEmpty().MaximumLength(500);
        RuleFor(x => x.BodyTemplateEn).NotEmpty().MaximumLength(5000);
        RuleFor(x => x.TitleTemplateAm).MaximumLength(500);
        RuleFor(x => x.BodyTemplateAm).MaximumLength(5000);
    }
}
