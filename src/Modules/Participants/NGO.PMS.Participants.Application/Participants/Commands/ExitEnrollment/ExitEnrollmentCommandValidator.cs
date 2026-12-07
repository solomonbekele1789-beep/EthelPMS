using FluentValidation;

namespace NGO.PMS.Participants.Application.Participants.Commands.ExitEnrollment;

public sealed class ExitEnrollmentCommandValidator : AbstractValidator<ExitEnrollmentCommand>
{
    public ExitEnrollmentCommandValidator()
    {
        RuleFor(x => x.EnrollmentId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
