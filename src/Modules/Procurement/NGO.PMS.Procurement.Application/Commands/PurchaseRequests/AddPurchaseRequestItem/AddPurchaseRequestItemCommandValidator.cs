using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.PurchaseRequests.AddPurchaseRequestItem;

public sealed class AddPurchaseRequestItemCommandValidator : AbstractValidator<AddPurchaseRequestItemCommand>
{
    public AddPurchaseRequestItemCommandValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Unit).NotEmpty().MaximumLength(50);
        RuleFor(x => x.EstimatedUnitCost).GreaterThan(0);
        RuleFor(x => x.Specification).MaximumLength(1000);
    }
}
