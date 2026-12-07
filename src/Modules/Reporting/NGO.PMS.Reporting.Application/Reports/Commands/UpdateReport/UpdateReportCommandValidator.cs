using FluentValidation;

namespace NGO.PMS.Reporting.Application.Reports.Commands.UpdateReport;

public sealed class UpdateReportCommandValidator : AbstractValidator<UpdateReportCommand>
{
    public UpdateReportCommandValidator()
    {
        RuleFor(x => x.ReportId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(500);
        RuleFor(x => x.ExecutiveSummary).MaximumLength(10000);
        RuleFor(x => x.Challenges).MaximumLength(10000);
        RuleFor(x => x.LessonsLearned).MaximumLength(10000);
        RuleFor(x => x.Recommendations).MaximumLength(10000);
        RuleFor(x => x.PlannedBudget).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ActualSpent).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CumulativeYtdSpent).GreaterThanOrEqualTo(0).When(x => x.CumulativeYtdSpent.HasValue);
    }
}
