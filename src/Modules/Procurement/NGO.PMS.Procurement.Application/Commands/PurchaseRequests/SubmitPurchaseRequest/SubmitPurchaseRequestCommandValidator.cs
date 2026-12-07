using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.PurchaseRequests.SubmitPurchaseRequest;

public sealed class SubmitPurchaseRequestCommandValidator : AbstractValidator<SubmitPurchaseRequestCommand>
{
    public SubmitPurchaseRequestCommandValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
    }
}
