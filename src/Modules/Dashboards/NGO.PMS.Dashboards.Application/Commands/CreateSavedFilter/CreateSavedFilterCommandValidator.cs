using FluentValidation;

namespace NGO.PMS.Dashboards.Application.Commands.CreateSavedFilter;

public sealed class CreateSavedFilterCommandValidator : AbstractValidator<CreateSavedFilterCommand>
{
    public CreateSavedFilterCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Module).NotEmpty().MaximumLength(100);
        RuleFor(x => x.FilterJson).MaximumLength(10000);
    }
}
