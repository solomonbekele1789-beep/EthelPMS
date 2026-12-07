using FluentValidation;

namespace NGO.PMS.Documents.Application.Commands.Documents.UploadNewVersion;

public sealed class UploadNewVersionCommandValidator : AbstractValidator<UploadNewVersionCommand>
{
    public UploadNewVersionCommandValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.StorageUrl).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.FileSizeBytes).GreaterThan(0);
        RuleFor(x => x.ContentType).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ChangeNotes).MaximumLength(1000);
    }
}
