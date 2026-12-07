using FluentValidation;

namespace NGO.PMS.Assets.Application.Commands.StockRequisitions.ApproveStockRequisition;

public sealed class ApproveStockRequisitionCommandValidator : AbstractValidator<ApproveStockRequisitionCommand>
{
    public ApproveStockRequisitionCommandValidator()
    {
        RuleFor(x => x.RequisitionId).NotEmpty();
    }
}
