using FluentValidation;

namespace NGO.PMS.Tasks.Application.Commands.Tasks.UpdateTaskProgress;

public sealed class UpdateTaskProgressCommandValidator : AbstractValidator<UpdateTaskProgressCommand>
{
    public UpdateTaskProgressCommandValidator()
    {
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.ProgressPercentage).InclusiveBetween(0, 100);
    }
}
