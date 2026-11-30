using MediatR;

namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.CreateSubscriptionPackage;

public record CreateSubscriptionPackageCommand(
    string Name,
    int MaxUsers,
    int MaxProjects,
    string[] IncludedModules,
    decimal PriceMonthlyUsd) : IRequest<Guid>;
