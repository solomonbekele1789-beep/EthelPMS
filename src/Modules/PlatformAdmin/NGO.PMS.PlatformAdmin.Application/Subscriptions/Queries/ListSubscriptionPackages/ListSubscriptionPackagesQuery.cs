using MediatR;
using NGO.PMS.PlatformAdmin.Application.Subscriptions.DTOs;

namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.Queries.ListSubscriptionPackages;

public record ListSubscriptionPackagesQuery(bool IncludeArchived = false) : IRequest<List<SubscriptionPackageDto>>;
