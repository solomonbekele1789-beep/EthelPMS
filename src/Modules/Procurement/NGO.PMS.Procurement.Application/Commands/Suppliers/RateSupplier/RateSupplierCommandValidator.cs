using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.Suppliers.RateSupplier;

public sealed class RateSupplierCommandValidator : AbstractValidator<RateSupplierCommand>
{
    public RateSupplierCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.Score).InclusiveBetween(0, 100);
    }
}
