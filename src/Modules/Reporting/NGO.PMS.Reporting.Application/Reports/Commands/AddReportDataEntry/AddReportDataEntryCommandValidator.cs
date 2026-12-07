using FluentValidation;

namespace NGO.PMS.Reporting.Application.Reports.Commands.AddReportDataEntry;

public sealed class AddReportDataEntryCommandValidator : AbstractValidator<AddReportDataEntryCommand>
{
    public AddReportDataEntryCommandValidator()
    {
        RuleFor(x => x.ReportSectionId).NotEmpty();
        RuleFor(x => x.Key).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Label).MaximumLength(500);
        RuleFor(x => x.StringValue).MaximumLength(5000);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
