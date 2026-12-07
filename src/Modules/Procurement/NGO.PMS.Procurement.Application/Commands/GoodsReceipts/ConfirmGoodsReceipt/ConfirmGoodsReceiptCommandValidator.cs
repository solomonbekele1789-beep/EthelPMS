using FluentValidation;

namespace NGO.PMS.Procurement.Application.Commands.GoodsReceipts.ConfirmGoodsReceipt;

public sealed class ConfirmGoodsReceiptCommandValidator : AbstractValidator<ConfirmGoodsReceiptCommand>
{
    public ConfirmGoodsReceiptCommandValidator()
    {
        RuleFor(x => x.GrnId).NotEmpty();
    }
}
