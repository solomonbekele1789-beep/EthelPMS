using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.Suppliers.BlacklistSupplier;

public sealed class BlacklistSupplierCommandValidator : AbstractValidator<BlacklistSupplierCommand>
{
    public BlacklistSupplierCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
