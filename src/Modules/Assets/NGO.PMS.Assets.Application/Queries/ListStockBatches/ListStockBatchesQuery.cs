using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Assets.Application.Abstractions;

namespace NGO.PMS.Assets.Application.Queries.ListStockBatches;

public record StockBatchDto(
    Guid Id,
    Guid StockItemId,
    Guid WarehouseId,
    string BatchNumber,
    DateTime? ExpiryDate,
    decimal QuantityAvailable,
    decimal UnitCost,
    string CurrencyCode,
    DateTime ReceivedDate,
    bool IsExpiringSoon,
    bool IsExpired);

public record ListStockBatchesQuery(
    Guid? WarehouseId = null,
    Guid? StockItemId = null,
    bool ExpiringOnly = false) : IRequest<List<StockBatchDto>>;

public class ListStockBatchesQueryHandler : IRequestHandler<ListStockBatchesQuery, List<StockBatchDto>>
{
    private readonly IAssetsDbContext _db;

    public ListStockBatchesQueryHandler(IAssetsDbContext db)
    {
        _db = db;
    }

    public async Task<List<StockBatchDto>> Handle(ListStockBatchesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.StockBatches.AsQueryable();

        if (request.WarehouseId.HasValue)
            query = query.Where(b => b.WarehouseId == request.WarehouseId.Value);

        if (request.StockItemId.HasValue)
            query = query.Where(b => b.StockItemId == request.StockItemId.Value);

        var batches = await query
            .OrderBy(b => b.ExpiryDate)
            .ToListAsync(cancellationToken);

        if (request.ExpiringOnly)
            batches = batches.Where(b => b.IsExpiringSoon()).ToList();

        return batches.Select(b => new StockBatchDto(
            b.Id, b.StockItemId, b.WarehouseId, b.BatchNumber,
            b.ExpiryDate, b.QuantityAvailable, b.UnitCost, b.CurrencyCode,
            b.ReceivedDate, b.IsExpiringSoon(), b.IsExpired()))
            .ToList();
    }
}
