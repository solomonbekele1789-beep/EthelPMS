using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.PlatformAdmin.Domain.Constants;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.PlatformAdmin.Application.Tenants.Commands.SuspendTenant;

public class SuspendTenantCommandHandler : IRequestHandler<SuspendTenantCommand>
{
    private readonly IPlatformDbContext _db;
    private readonly ITenantCacheInvalidator? _cacheInvalidator;
    private readonly ITenantSessionRevoker? _sessionRevoker;

    public SuspendTenantCommandHandler(
        IPlatformDbContext db,
        ITenantCacheInvalidator? cacheInvalidator = null,
        ITenantSessionRevoker? sessionRevoker = null)
    {
        _db = db;
        _cacheInvalidator = cacheInvalidator;
        _sessionRevoker = sessionRevoker;
    }

    public async Task Handle(SuspendTenantCommand request, CancellationToken cancellationToken)
    {
        var tenant = await _db.Tenants
            .FirstOrDefaultAsync(t => t.Id == request.TenantId, cancellationToken)
            ?? throw new NotFoundException("Tenant", request.TenantId);

        if (tenant.Status is TenantStatus.Suspended or TenantStatus.Decommissioned)
            throw new BusinessRuleException($"Tenant is already '{tenant.Status}' and cannot be suspended.");

        tenant.Suspend(request.Reason);
        await _db.SaveChangesAsync(cancellationToken);

        _cacheInvalidator?.Invalidate(tenant.Id);
        if (_sessionRevoker is not null)
            await _sessionRevoker.RevokeAllForTenantAsync(tenant.Id, cancellationToken);
    }
}
