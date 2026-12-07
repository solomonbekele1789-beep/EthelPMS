using FluentValidation;

namespace NGO.PMS.Projects.Application.ResultsFramework.Commands.DeleteIndicator;

public sealed class DeleteIndicatorCommandValidator : AbstractValidator<DeleteIndicatorCommand>
{
    public DeleteIndicatorCommandValidator()
    {
        RuleFor(x => x.IndicatorId).NotEmpty();
    }
}
