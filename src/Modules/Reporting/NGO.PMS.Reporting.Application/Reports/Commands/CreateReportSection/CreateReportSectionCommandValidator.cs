using FluentValidation;

namespace NGO.PMS.Reporting.Application.Reports.Commands.CreateReportSection;

public sealed class CreateReportSectionCommandValidator : AbstractValidator<CreateReportSectionCommand>
{
    public CreateReportSectionCommandValidator()
    {
        RuleFor(x => x.ReportId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Content).MaximumLength(50000);
    }
}
