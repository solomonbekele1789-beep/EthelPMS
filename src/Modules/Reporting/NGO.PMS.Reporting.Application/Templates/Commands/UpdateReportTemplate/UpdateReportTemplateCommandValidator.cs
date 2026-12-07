using FluentValidation;

namespace NGO.PMS.Reporting.Application.Templates.Commands.UpdateReportTemplate;

public sealed class UpdateReportTemplateCommandValidator : AbstractValidator<UpdateReportTemplateCommand>
{
    public UpdateReportTemplateCommandValidator()
    {
        RuleFor(x => x.TemplateId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.RequiredApprovalLevels).InclusiveBetween(1, 5);
        RuleFor(x => x.SubmissionDeadlineDays).GreaterThan(0);
    }
}
