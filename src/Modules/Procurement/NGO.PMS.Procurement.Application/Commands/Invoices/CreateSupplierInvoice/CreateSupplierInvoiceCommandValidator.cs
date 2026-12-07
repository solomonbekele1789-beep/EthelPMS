using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.Invoices.CreateSupplierInvoice;

public sealed class CreateSupplierInvoiceCommandValidator : AbstractValidator<CreateSupplierInvoiceCommand>
{
    public CreateSupplierInvoiceCommandValidator()
    {
        RuleFor(x => x.InvoiceNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.PurchaseOrderId).NotEmpty();
        RuleFor(x => x.InvoiceAmount).GreaterThan(0);
        RuleFor(x => x.InvoiceDate).NotEmpty();
        RuleFor(x => x.DueDate)
            .GreaterThanOrEqualTo(x => x.InvoiceDate)
            .When(x => x.DueDate.HasValue)
            .WithMessage("Due date must not be before invoice date.");
    }
}
