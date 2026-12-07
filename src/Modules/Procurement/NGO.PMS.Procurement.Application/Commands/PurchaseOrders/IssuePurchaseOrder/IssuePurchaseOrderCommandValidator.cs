using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.PurchaseOrders.IssuePurchaseOrder;

public sealed class IssuePurchaseOrderCommandValidator : AbstractValidator<IssuePurchaseOrderCommand>
{
    public IssuePurchaseOrderCommandValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty();
    }
}
