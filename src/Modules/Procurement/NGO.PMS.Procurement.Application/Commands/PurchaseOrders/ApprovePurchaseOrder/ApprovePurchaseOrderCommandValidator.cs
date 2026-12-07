using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.PurchaseOrders.ApprovePurchaseOrder;

public sealed class ApprovePurchaseOrderCommandValidator : AbstractValidator<ApprovePurchaseOrderCommand>
{
    public ApprovePurchaseOrderCommandValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty();
        RuleFor(x => x.CurrencyCode).MaximumLength(3);
    }
}
