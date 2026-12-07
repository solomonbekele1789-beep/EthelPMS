using FluentValidation;

namespace NGO.PMS.Donors.Application.Commands.RecordCommunication;

public sealed class RecordCommunicationCommandValidator : AbstractValidator<RecordCommunicationCommand>
{
    public RecordCommunicationCommandValidator()
    {
        RuleFor(x => x.DonorId).NotEmpty();
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Content).MaximumLength(10000);
        RuleFor(x => x.CommunicationDate).NotEmpty();
        RuleFor(x => x.ContactedBy).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Outcome).MaximumLength(1000);
    }
}
