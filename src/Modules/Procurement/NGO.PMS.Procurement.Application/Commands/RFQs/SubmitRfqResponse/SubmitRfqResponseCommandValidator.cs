using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.RFQs.SubmitRfqResponse;

public sealed class SubmitRfqResponseCommandValidator : AbstractValidator<SubmitRfqResponseCommand>
{
    public SubmitRfqResponseCommandValidator()
    {
        RuleFor(x => x.RfqId).NotEmpty();
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.TotalQuotedAmount).GreaterThan(0);
        RuleFor(x => x.DeliveryDays).GreaterThan(0);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
