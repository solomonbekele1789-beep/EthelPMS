using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Assets.Application.Abstractions;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Assets.Application.Commands.StockRequisitions.ApproveStockRequisition;

public record ApproveStockRequisitionCommand(Guid RequisitionId) : IRequest;

public class ApproveStockRequisitionCommandHandler : IRequestHandler<ApproveStockRequisitionCommand>
{
    private readonly IAssetsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ApproveStockRequisitionCommandHandler(IAssetsDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ApproveStockRequisitionCommand request, CancellationToken cancellationToken)
    {
        var requisition = await _db.StockRequisitions
            .FirstOrDefaultAsync(r => r.Id == request.RequisitionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Stock requisition {request.RequisitionId} not found.");

        requisition.Approve(_currentUser.UserId);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
