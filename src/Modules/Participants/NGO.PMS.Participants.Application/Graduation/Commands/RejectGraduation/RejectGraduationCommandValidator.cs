using FluentValidation;

namespace NGO.PMS.Participants.Application.Graduation.Commands.RejectGraduation;

public sealed class RejectGraduationCommandValidator : AbstractValidator<RejectGraduationCommand>
{
    public RejectGraduationCommandValidator()
    {
        RuleFor(x => x.DecisionId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
