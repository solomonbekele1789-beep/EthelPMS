using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.PurchaseRequests.ApprovePurchaseRequest;

public sealed class ApprovePurchaseRequestCommandValidator : AbstractValidator<ApprovePurchaseRequestCommand>
{
    public ApprovePurchaseRequestCommandValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
    }
}
