using MediatR;

namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.UpdateSubscriptionPackage;

public record UpdateSubscriptionPackageCommand(
    Guid Id,
    string Name,
    int MaxUsers,
    int MaxProjects,
    string[] IncludedModules,
    decimal PriceMonthlyUsd,
    string? Code = null,
    string? Description = null,
    string? BadgeText = null,
    int? SortOrder = null,
    decimal? PriceAnnualUsd = null,
    decimal? PriceMonthlyEtb = null,
    decimal? PriceAnnualEtb = null,
    int? MaxStorageMb = null,
    int? ApiRequestsPerMinute = null,
    bool? IsPublic = null) : IRequest;
