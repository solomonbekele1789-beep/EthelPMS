using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.Payments.CreatePaymentRequest;

public sealed class CreatePaymentRequestCommandValidator : AbstractValidator<CreatePaymentRequestCommand>
{
    public CreatePaymentRequestCommandValidator()
    {
        RuleFor(x => x.ReferenceNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SupplierInvoiceId).NotEmpty();
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.PaymentMethod).MaximumLength(100);
        RuleFor(x => x.BankDetails).MaximumLength(500);
    }
}
