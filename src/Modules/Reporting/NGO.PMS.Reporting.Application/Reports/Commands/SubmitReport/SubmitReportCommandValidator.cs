using FluentValidation;

namespace NGO.PMS.Reporting.Application.Reports.Commands.SubmitReport;

public sealed class SubmitReportCommandValidator : AbstractValidator<SubmitReportCommand>
{
    public SubmitReportCommandValidator()
    {
        RuleFor(x => x.ReportId).NotEmpty();
    }
}
