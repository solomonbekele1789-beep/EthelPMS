using FluentValidation;

namespace NGO.PMS.Chat.Application.Commands.RemoveParticipant;

public sealed class RemoveParticipantCommandValidator : AbstractValidator<RemoveParticipantCommand>
{
    public RemoveParticipantCommandValidator()
    {
        RuleFor(x => x.ChatRoomId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
    }
}
