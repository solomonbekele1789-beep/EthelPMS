using FluentValidation;

namespace NGO.PMS.Donors.Application.Commands.SubmitGrantReport;

public sealed class SubmitGrantReportCommandValidator : AbstractValidator<SubmitGrantReportCommand>
{
    public SubmitGrantReportCommandValidator()
    {
        RuleFor(x => x.ReportId).NotEmpty();
        RuleFor(x => x.FileUrl).MaximumLength(2000);
    }
}
