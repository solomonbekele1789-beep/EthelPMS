using FluentValidation;

namespace NGO.PMS.Projects.Application.Projects.Commands.SubmitProject;

public sealed class SubmitProjectCommandValidator : AbstractValidator<SubmitProjectCommand>
{
    public SubmitProjectCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
    }
}
