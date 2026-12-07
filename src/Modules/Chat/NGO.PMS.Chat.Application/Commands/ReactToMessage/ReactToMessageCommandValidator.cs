using FluentValidation;

namespace NGO.PMS.Chat.Application.Commands.ReactToMessage;

public sealed class ReactToMessageCommandValidator : AbstractValidator<ReactToMessageCommand>
{
    public ReactToMessageCommandValidator()
    {
        RuleFor(x => x.MessageId).NotEmpty();
        RuleFor(x => x.Emoji).NotEmpty().MaximumLength(10);
    }
}
