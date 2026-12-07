using FluentValidation;

namespace NGO.PMS.Tasks.Application.Commands.TaskApprovals.ApproveTask;

public sealed class ApproveTaskCommandValidator : AbstractValidator<ApproveTaskCommand>
{
    public ApproveTaskCommandValidator()
    {
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.ApprovalLevel).GreaterThan(0);
        RuleFor(x => x.Comments).MaximumLength(1000);
    }
}
