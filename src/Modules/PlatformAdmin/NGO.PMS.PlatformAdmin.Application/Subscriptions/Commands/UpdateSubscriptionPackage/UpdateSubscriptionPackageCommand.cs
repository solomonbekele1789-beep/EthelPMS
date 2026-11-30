using MediatR;

namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.UpdateSubscriptionPackage;

public record UpdateSubscriptionPackageCommand(
    Guid Id,
    string Name,
    int MaxUsers,
    int MaxProjects,
    string[] IncludedModules,
    decimal PriceMonthlyUsd) : IRequest;
