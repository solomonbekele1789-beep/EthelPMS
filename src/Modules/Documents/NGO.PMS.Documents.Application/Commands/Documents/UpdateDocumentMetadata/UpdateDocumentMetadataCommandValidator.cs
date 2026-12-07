using FluentValidation;

namespace NGO.PMS.Documents.Application.Commands.Documents.UpdateDocumentMetadata;

public sealed class UpdateDocumentMetadataCommandValidator : AbstractValidator<UpdateDocumentMetadataCommand>
{
    public UpdateDocumentMetadataCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.DisplayName).MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Tags).MaximumLength(500);
        RuleFor(x => x.LinkedEntityType).MaximumLength(100);
    }
}
