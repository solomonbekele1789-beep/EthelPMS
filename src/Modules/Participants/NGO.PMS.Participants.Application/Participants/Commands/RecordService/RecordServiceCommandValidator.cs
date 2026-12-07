using FluentValidation;

namespace NGO.PMS.Participants.Application.Participants.Commands.RecordService;

public sealed class RecordServiceCommandValidator : AbstractValidator<RecordServiceCommand>
{
    public RecordServiceCommandValidator()
    {
        RuleFor(x => x.ParticipantId).NotEmpty();
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.ServiceName).NotEmpty().MaximumLength(300);
        RuleFor(x => x.ServiceDate).NotEmpty();
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Quantity).GreaterThan(0).When(x => x.Quantity.HasValue);
        RuleFor(x => x.Unit).MaximumLength(50);
    }
}
