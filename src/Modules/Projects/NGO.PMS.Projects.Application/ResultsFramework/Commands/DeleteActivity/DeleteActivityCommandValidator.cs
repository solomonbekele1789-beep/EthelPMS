using FluentValidation;

namespace NGO.PMS.Projects.Application.ResultsFramework.Commands.DeleteActivity;

public sealed class DeleteActivityCommandValidator : AbstractValidator<DeleteActivityCommand>
{
    public DeleteActivityCommandValidator()
    {
        RuleFor(x => x.ActivityId).NotEmpty();
    }
}
