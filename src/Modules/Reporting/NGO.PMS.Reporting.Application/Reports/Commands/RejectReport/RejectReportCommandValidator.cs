using FluentValidation;

namespace NGO.PMS.Reporting.Application.Reports.Commands.RejectReport;

public sealed class RejectReportCommandValidator : AbstractValidator<RejectReportCommand>
{
    public RejectReportCommandValidator()
    {
        RuleFor(x => x.ReportId).NotEmpty();
        RuleFor(x => x.ApprovalLevel).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
