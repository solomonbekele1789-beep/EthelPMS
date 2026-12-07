using FluentValidation;

namespace NGO.PMS.Reporting.Application.Reports.Commands.AddReportComment;

public sealed class AddReportCommentCommandValidator : AbstractValidator<AddReportCommentCommand>
{
    public AddReportCommentCommandValidator()
    {
        RuleFor(x => x.ReportId).NotEmpty();
        RuleFor(x => x.Content).NotEmpty().MaximumLength(5000);
    }
}
