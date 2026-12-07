using FluentValidation;

namespace NGO.PMS.Documents.Application.Commands.Folders.MoveFolder;

public sealed class MoveFolderCommandValidator : AbstractValidator<MoveFolderCommand>
{
    public MoveFolderCommandValidator()
    {
        RuleFor(x => x.FolderId).NotEmpty();
        RuleFor(x => x.FolderId).NotEqual(x => x.ParentFolderId ?? Guid.Empty)
            .When(x => x.ParentFolderId.HasValue)
            .WithMessage("A folder cannot be its own parent.");
    }
}
