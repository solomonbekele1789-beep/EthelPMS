using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.PlatformAdmin.Domain.Entities;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.CreateSubscriptionPackage;

public class CreateSubscriptionPackageCommandHandler : IRequestHandler<CreateSubscriptionPackageCommand, Guid>
{
    private readonly IPlatformDbContext _db;

    public CreateSubscriptionPackageCommandHandler(IPlatformDbContext db) => _db = db;

    public async Task<Guid> Handle(CreateSubscriptionPackageCommand request, CancellationToken cancellationToken)
    {
        var nameExists = await _db.SubscriptionPackages
            .AnyAsync(p => p.Name == request.Name.Trim(), cancellationToken);

        if (nameExists)
            throw new BusinessRuleException($"A subscription package named '{request.Name}' already exists.");

        var package = SubscriptionPackage.Create(
            request.Name.Trim(),
            request.MaxUsers,
            request.MaxProjects,
            request.IncludedModules,
            request.PriceMonthlyUsd,
            request.Code,
            request.Description,
            request.BadgeText,
            request.SortOrder,
            request.PriceAnnualUsd,
            request.PriceMonthlyEtb,
            request.PriceAnnualEtb,
            request.MaxStorageMb,
            request.ApiRequestsPerMinute,
            request.IsPublic);

        _db.SubscriptionPackages.Add(package);
        await _db.SaveChangesAsync(cancellationToken);

        return package.Id;
    }
}
