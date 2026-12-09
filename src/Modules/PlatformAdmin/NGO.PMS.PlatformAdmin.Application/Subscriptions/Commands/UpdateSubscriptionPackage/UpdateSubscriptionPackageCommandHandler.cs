using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.UpdateSubscriptionPackage;

public class UpdateSubscriptionPackageCommandHandler : IRequestHandler<UpdateSubscriptionPackageCommand>
{
    private readonly IPlatformDbContext _db;

    public UpdateSubscriptionPackageCommandHandler(IPlatformDbContext db) => _db = db;

    public async Task Handle(UpdateSubscriptionPackageCommand request, CancellationToken cancellationToken)
    {
        var package = await _db.SubscriptionPackages
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("SubscriptionPackage", request.Id);

        var nameConflict = await _db.SubscriptionPackages
            .AnyAsync(p => p.Name == request.Name.Trim() && p.Id != request.Id, cancellationToken);

        if (nameConflict)
            throw new BusinessRuleException($"A subscription package named '{request.Name}' already exists.");

        package.Update(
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

        await _db.SaveChangesAsync(cancellationToken);
    }
}
