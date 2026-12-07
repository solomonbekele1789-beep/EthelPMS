using FluentValidation;

namespace NGO.PMS.Tasks.Application.Commands.Tasks.AssignTask;

public sealed class AssignTaskCommandValidator : AbstractValidator<AssignTaskCommand>
{
    public AssignTaskCommandValidator()
    {
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.AssignedToUserId).NotEmpty();
        RuleFor(x => x.AssignedToName).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Role).MaximumLength(100);
    }
}
