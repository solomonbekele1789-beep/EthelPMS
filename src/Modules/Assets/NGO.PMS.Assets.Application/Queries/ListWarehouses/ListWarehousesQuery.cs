using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Assets.Application.Abstractions;
using NGO.PMS.Assets.Domain.Entities;

namespace NGO.PMS.Assets.Application.Queries.ListWarehouses;

public record WarehouseDto(Guid Id, string Code, string Name, string? LocationAddress, Guid? ManagerUserId, bool IsActive);

public record ListWarehousesQuery(bool ActiveOnly = false) : IRequest<List<WarehouseDto>>;

public class ListWarehousesQueryHandler : IRequestHandler<ListWarehousesQuery, List<WarehouseDto>>
{
    private readonly IAssetsDbContext _db;

    public ListWarehousesQueryHandler(IAssetsDbContext db)
    {
        _db = db;
    }

    public async Task<List<WarehouseDto>> Handle(ListWarehousesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Warehouses.AsQueryable();

        if (request.ActiveOnly)
            query = query.Where(w => w.IsActive);

        return await query
            .OrderBy(w => w.Name)
            .Select(w => new WarehouseDto(w.Id, w.Code, w.Name, w.LocationAddress, w.ManagerUserId, w.IsActive))
            .ToListAsync(cancellationToken);
    }
}
