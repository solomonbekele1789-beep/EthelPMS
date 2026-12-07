using FluentValidation;

namespace NGO.PMS.Participants.Application.Participants.Commands.UpdateParticipantAddress;

public sealed class UpdateParticipantAddressCommandValidator : AbstractValidator<UpdateParticipantAddressCommand>
{
    public UpdateParticipantAddressCommandValidator()
    {
        RuleFor(x => x.ParticipantId).NotEmpty();
        RuleFor(x => x.Region).MaximumLength(100);
        RuleFor(x => x.Zone).MaximumLength(100);
        RuleFor(x => x.Woreda).MaximumLength(100);
        RuleFor(x => x.Kebele).MaximumLength(100);
        RuleFor(x => x.Address).MaximumLength(500);
    }
}
