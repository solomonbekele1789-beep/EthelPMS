using FluentValidation;

namespace NGO.PMS.Tasks.Application.Commands.TaskApprovals.SubmitTaskForApproval;

public sealed class SubmitTaskForApprovalCommandValidator : AbstractValidator<SubmitTaskForApprovalCommand>
{
    public SubmitTaskForApprovalCommandValidator()
    {
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.Comments).MaximumLength(1000);
    }
}
