using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Administration.Application.Abstractions;
using NGO.PMS.Administration.Application.DTOs;
using NGO.PMS.Administration.Domain.Enums;

namespace NGO.PMS.Administration.Application.Queries;

public sealed record ListOfficeFacilitiesQuery() : IRequest<IReadOnlyList<OfficeFacilityDto>>;

public sealed class ListOfficeFacilitiesQueryHandler : IRequestHandler<ListOfficeFacilitiesQuery, IReadOnlyList<OfficeFacilityDto>>
{
    private readonly IAdministrationDbContext _db;
    public ListOfficeFacilitiesQueryHandler(IAdministrationDbContext db) => _db = db;

    public async Task<IReadOnlyList<OfficeFacilityDto>> Handle(ListOfficeFacilitiesQuery request, CancellationToken cancellationToken)
    {
        return await _db.OfficeFacilities.AsNoTracking()
            .OrderBy(x => x.Code)
            .Select(x => new OfficeFacilityDto(
                x.Id, x.Code, x.Name, x.FacilityType, x.Address, x.Capacity,
                x.MonthlyLeaseCost, x.CurrencyCode, x.LeaseEndDate, x.IsActive))
            .ToListAsync(cancellationToken);
    }
}

public sealed record ListOfficeSupplyItemsQuery() : IRequest<IReadOnlyList<OfficeSupplyItemDto>>;

public sealed class ListOfficeSupplyItemsQueryHandler : IRequestHandler<ListOfficeSupplyItemsQuery, IReadOnlyList<OfficeSupplyItemDto>>
{
    private readonly IAdministrationDbContext _db;
    public ListOfficeSupplyItemsQueryHandler(IAdministrationDbContext db) => _db = db;

    public async Task<IReadOnlyList<OfficeSupplyItemDto>> Handle(ListOfficeSupplyItemsQuery request, CancellationToken cancellationToken)
    {
        var items = await _db.OfficeSupplyItems.AsNoTracking().OrderBy(x => x.Sku).ToListAsync(cancellationToken);
        return items.Select(x => new OfficeSupplyItemDto(
            x.Id, x.Sku, x.Name, x.Category, x.UnitOfMeasure,
            x.QuantityOnHand, x.ReorderLevel, x.NeedsReorder, x.FacilityId)).ToList();
    }
}

public sealed record ListAdminRequestsQuery() : IRequest<IReadOnlyList<AdminServiceRequestDto>>;

public sealed class ListAdminRequestsQueryHandler : IRequestHandler<ListAdminRequestsQuery, IReadOnlyList<AdminServiceRequestDto>>
{
    private readonly IAdministrationDbContext _db;
    public ListAdminRequestsQueryHandler(IAdministrationDbContext db) => _db = db;

    public async Task<IReadOnlyList<AdminServiceRequestDto>> Handle(ListAdminRequestsQuery request, CancellationToken cancellationToken)
    {
        return await _db.AdminServiceRequests.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new AdminServiceRequestDto(
                x.Id, x.RequestNumber, x.Category, x.Priority, x.Subject,
                x.Description, x.NeededByDate, x.Status, x.CompletedAt, x.ResolutionNotes))
            .ToListAsync(cancellationToken);
    }
}

public sealed record GetAdministrationSummaryQuery() : IRequest<AdministrationSummaryDto>;

public sealed class GetAdministrationSummaryQueryHandler : IRequestHandler<GetAdministrationSummaryQuery, AdministrationSummaryDto>
{
    private readonly IAdministrationDbContext _db;
    public GetAdministrationSummaryQueryHandler(IAdministrationDbContext db) => _db = db;

    public async Task<AdministrationSummaryDto> Handle(GetAdministrationSummaryQuery request, CancellationToken cancellationToken)
    {
        var activeFacilities = await _db.OfficeFacilities.AsNoTracking().CountAsync(x => x.IsActive, cancellationToken);
        var supplies = await _db.OfficeSupplyItems.AsNoTracking().ToListAsync(cancellationToken);
        var lowStock = supplies.Count(x => x.NeedsReorder);
        var openReqs = await _db.AdminServiceRequests.AsNoTracking()
            .CountAsync(x => x.Status == AdminRequestStatus.Submitted || x.Status == AdminRequestStatus.Approved || x.Status == AdminRequestStatus.InProgress, cancellationToken);

        return new AdministrationSummaryDto(activeFacilities, supplies.Count, lowStock, openReqs);
    }
}
