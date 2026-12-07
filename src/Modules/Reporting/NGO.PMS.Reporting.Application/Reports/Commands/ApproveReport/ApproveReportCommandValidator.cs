using FluentValidation;

namespace NGO.PMS.Reporting.Application.Reports.Commands.ApproveReport;

public sealed class ApproveReportCommandValidator : AbstractValidator<ApproveReportCommand>
{
    public ApproveReportCommandValidator()
    {
        RuleFor(x => x.ReportId).NotEmpty();
        RuleFor(x => x.ApprovalLevel).GreaterThan(0);
        RuleFor(x => x.Comments).MaximumLength(2000);
    }
}
