using FluentValidation;

namespace NGO.PMS.Donors.Application.Commands.ActivateGrant;

public sealed class ActivateGrantCommandValidator : AbstractValidator<ActivateGrantCommand>
{
    public ActivateGrantCommandValidator()
    {
        RuleFor(x => x.GrantId).NotEmpty();
    }
}
