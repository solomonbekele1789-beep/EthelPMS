using FluentValidation;

namespace NGO.PMS.Projects.Application.ResultsFramework.Commands.DeleteOutput;

public sealed class DeleteOutputCommandValidator : AbstractValidator<DeleteOutputCommand>
{
    public DeleteOutputCommandValidator()
    {
        RuleFor(x => x.OutputId).NotEmpty();
    }
}
