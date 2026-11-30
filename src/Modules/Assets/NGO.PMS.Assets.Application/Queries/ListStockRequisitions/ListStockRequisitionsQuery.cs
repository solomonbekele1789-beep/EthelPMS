using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Assets.Application.Abstractions;
using NGO.PMS.Assets.Domain.Entities;

namespace NGO.PMS.Assets.Application.Queries.ListStockRequisitions;

public record StockRequisitionDto(
    Guid Id,
    string RequisitionNumber,
    Guid WarehouseId,
    Guid RequestedByUserId,
    Guid? ProjectId,
    RequisitionStatus Status,
    Guid? ApprovedBy,
    DateTimeOffset? ApprovedAt,
    int LineCount,
    DateTimeOffset CreatedAt);

public record ListStockRequisitionsQuery(
    Guid? WarehouseId = null,
    RequisitionStatus? Status = null) : IRequest<List<StockRequisitionDto>>;

public class ListStockRequisitionsQueryHandler : IRequestHandler<ListStockRequisitionsQuery, List<StockRequisitionDto>>
{
    private readonly IAssetsDbContext _db;

    public ListStockRequisitionsQueryHandler(IAssetsDbContext db)
    {
        _db = db;
    }

    public async Task<List<StockRequisitionDto>> Handle(ListStockRequisitionsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.StockRequisitions.Include(r => r.Lines).AsQueryable();

        if (request.WarehouseId.HasValue)
            query = query.Where(r => r.WarehouseId == request.WarehouseId.Value);

        if (request.Status.HasValue)
            query = query.Where(r => r.Status == request.Status.Value);

        return await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new StockRequisitionDto(
                r.Id, r.RequisitionNumber, r.WarehouseId, r.RequestedByUserId,
                r.ProjectId, r.Status, r.ApprovedBy, r.ApprovedAt,
                r.Lines.Count, r.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
