using NGO.PMS.Administration.Domain.Enums;

namespace NGO.PMS.Administration.Application.DTOs;

public sealed record OfficeFacilityDto(
    Guid Id,
    string Code,
    string Name,
    FacilityType FacilityType,
    string Address,
    int Capacity,
    decimal? MonthlyLeaseCost,
    string CurrencyCode,
    DateTime? LeaseEndDate,
    bool IsActive);

public sealed record OfficeSupplyItemDto(
    Guid Id,
    string Sku,
    string Name,
    string Category,
    string UnitOfMeasure,
    decimal QuantityOnHand,
    decimal ReorderLevel,
    bool NeedsReorder,
    Guid? FacilityId);

public sealed record AdminServiceRequestDto(
    Guid Id,
    string RequestNumber,
    AdminRequestCategory Category,
    AdminRequestPriority Priority,
    string Subject,
    string Description,
    DateTime? NeededByDate,
    AdminRequestStatus Status,
    DateTime? CompletedAt,
    string? ResolutionNotes);

public sealed record AdministrationSummaryDto(
    int ActiveFacilities,
    int SupplyItemsCount,
    int LowStockSupplies,
    int OpenRequests);
