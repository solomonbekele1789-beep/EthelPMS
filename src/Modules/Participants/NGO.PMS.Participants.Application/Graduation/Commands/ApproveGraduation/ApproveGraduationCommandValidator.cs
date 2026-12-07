using FluentValidation;

namespace NGO.PMS.Participants.Application.Graduation.Commands.ApproveGraduation;

public sealed class ApproveGraduationCommandValidator : AbstractValidator<ApproveGraduationCommand>
{
    public ApproveGraduationCommandValidator()
    {
        RuleFor(x => x.DecisionId).NotEmpty();
    }
}
