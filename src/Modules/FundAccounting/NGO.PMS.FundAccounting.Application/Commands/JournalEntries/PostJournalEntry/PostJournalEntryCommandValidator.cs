using FluentValidation;

namespace NGO.PMS.FundAccounting.Application.Commands.JournalEntries.PostJournalEntry;

public sealed class PostJournalEntryCommandValidator
    : AbstractValidator<PostJournalEntryCommand>
{
    public PostJournalEntryCommandValidator()
    {
        RuleFor(x => x.JournalEntryId)
            .NotEmpty();
    }
}
