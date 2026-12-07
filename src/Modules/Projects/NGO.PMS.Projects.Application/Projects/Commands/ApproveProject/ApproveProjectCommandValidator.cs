using FluentValidation;

namespace NGO.PMS.Projects.Application.Projects.Commands.ApproveProject;

public sealed class ApproveProjectCommandValidator : AbstractValidator<ApproveProjectCommand>
{
    public ApproveProjectCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
    }
}
