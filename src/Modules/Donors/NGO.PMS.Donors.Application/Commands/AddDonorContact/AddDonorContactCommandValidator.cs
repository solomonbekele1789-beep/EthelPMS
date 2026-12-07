using FluentValidation;

namespace NGO.PMS.Donors.Application.Commands.AddDonorContact;

public sealed class AddDonorContactCommandValidator : AbstractValidator<AddDonorContactCommand>
{
    public AddDonorContactCommandValidator()
    {
        RuleFor(x => x.DonorId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
        RuleFor(x => x.Title).MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(50);
    }
}
