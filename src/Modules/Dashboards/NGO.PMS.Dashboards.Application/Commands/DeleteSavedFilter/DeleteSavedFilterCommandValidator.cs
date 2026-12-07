using FluentValidation;

namespace NGO.PMS.Dashboards.Application.Commands.DeleteSavedFilter;

public sealed class DeleteSavedFilterCommandValidator : AbstractValidator<DeleteSavedFilterCommand>
{
    public DeleteSavedFilterCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
