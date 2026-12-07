using FluentValidation;

namespace NGO.PMS.Reporting.Application.Templates.Commands.AddTemplateSection;

public sealed class AddTemplateSectionCommandValidator : AbstractValidator<AddTemplateSectionCommand>
{
    public AddTemplateSectionCommandValidator()
    {
        RuleFor(x => x.ReportTemplateId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Instructions).MaximumLength(2000);
    }
}
