namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.DTOs;

public record SubscriptionPackageDto(
    Guid Id,
    string Name,
    int MaxUsers,
    int MaxProjects,
    decimal PriceMonthlyUsd,
    string[] IncludedModules,
    string? Code = null,
    string? Description = null,
    string? BadgeText = null,
    int SortOrder = 0,
    decimal PriceAnnualUsd = 0,
    decimal PriceMonthlyEtb = 0,
    decimal PriceAnnualEtb = 0,
    int MaxStorageMb = 2048,
    int ApiRequestsPerMinute = 300,
    bool IsPublic = true,
    bool IsActive = true,
    bool IsArchived = false);
