using FluentValidation;

namespace NGO.PMS.Participants.Application.Participants.Commands.AddHouseholdMember;

public sealed class AddHouseholdMemberCommandValidator : AbstractValidator<AddHouseholdMemberCommand>
{
    public AddHouseholdMemberCommandValidator()
    {
        RuleFor(x => x.HouseholdCode).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ParticipantId).NotEmpty();
        RuleFor(x => x.RelationshipToHead).MaximumLength(100);
        RuleFor(x => x.HouseholdSize).GreaterThan(0).When(x => x.HouseholdSize.HasValue);
    }
}
