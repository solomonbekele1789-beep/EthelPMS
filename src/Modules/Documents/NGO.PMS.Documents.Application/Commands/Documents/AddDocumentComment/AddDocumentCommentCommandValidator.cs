using FluentValidation;

namespace NGO.PMS.Documents.Application.Commands.Documents.AddDocumentComment;

public sealed class AddDocumentCommentCommandValidator : AbstractValidator<AddDocumentCommentCommand>
{
    public AddDocumentCommentCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.Content).NotEmpty().MaximumLength(5000);
    }
}
