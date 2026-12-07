using FluentValidation;

namespace NGO.PMS.Tasks.Application.Commands.TaskApprovals.RejectTask;

public sealed class RejectTaskCommandValidator : AbstractValidator<RejectTaskCommand>
{
    public RejectTaskCommandValidator()
    {
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.ApprovalLevel).GreaterThan(0);
        RuleFor(x => x.Comments).MaximumLength(1000);
    }
}
