using FluentValidation;

namespace NGO.PMS.Tasks.Application.Commands.TaskLists.CreateTaskList;

public sealed class CreateTaskListCommandValidator : AbstractValidator<CreateTaskListCommand>
{
    public CreateTaskListCommandValidator()
    {
        RuleFor(x => x.TaskBoardId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Color).MaximumLength(20);
    }
}
