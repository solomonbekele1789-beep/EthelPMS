using MediatR;

namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.CreateSubscriptionPackage;

public record CreateSubscriptionPackageCommand(
    string Name,
    int MaxUsers,
    int MaxProjects,
    string[] IncludedModules,
    decimal PriceMonthlyUsd,
    string? Code = null,
    string? Description = null,
    string? BadgeText = null,
    int SortOrder = 0,
    decimal PriceAnnualUsd = 0,
    decimal PriceMonthlyEtb = 0,
    decimal PriceAnnualEtb = 0,
    int MaxStorageMb = 2048,
    int ApiRequestsPerMinute = 300,
    bool IsPublic = true) : IRequest<Guid>;
