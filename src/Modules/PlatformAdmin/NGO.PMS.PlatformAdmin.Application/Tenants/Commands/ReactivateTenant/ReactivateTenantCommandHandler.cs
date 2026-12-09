using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.PlatformAdmin.Domain.Constants;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.PlatformAdmin.Application.Tenants.Commands.ReactivateTenant;

public class ReactivateTenantCommandHandler : IRequestHandler<ReactivateTenantCommand>
{
    private readonly IPlatformDbContext _db;
    private readonly ITenantCacheInvalidator? _cacheInvalidator;

    public ReactivateTenantCommandHandler(
        IPlatformDbContext db,
        ITenantCacheInvalidator? cacheInvalidator = null)
    {
        _db = db;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task Handle(ReactivateTenantCommand request, CancellationToken cancellationToken)
    {
        var tenant = await _db.Tenants
            .FirstOrDefaultAsync(t => t.Id == request.TenantId, cancellationToken)
            ?? throw new NotFoundException("Tenant", request.TenantId);

        if (tenant.Status is not (TenantStatus.Suspended or TenantStatus.Paused or TenantStatus.TrialExpired))
            throw new BusinessRuleException("Only suspended, paused, or expired-trial tenants can be reactivated.");

        tenant.Reactivate();
        await _db.SaveChangesAsync(cancellationToken);
        _cacheInvalidator?.Invalidate(tenant.Id);
    }
}
