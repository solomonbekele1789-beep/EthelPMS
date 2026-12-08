using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Application.Services;

public interface IScopeClassifier
{
    Task<IncidentScope> ClassifyAsync(int distinctAffectedTenants, CancellationToken ct);
}

public sealed class ScopeClassifier : IScopeClassifier
{
    private readonly IActiveTenantCounter _tenantCounter;

    public ScopeClassifier(IActiveTenantCounter tenantCounter)
        => _tenantCounter = tenantCounter;

    public async Task<IncidentScope> ClassifyAsync(int distinctAffectedTenants, CancellationToken ct)
    {
        if (distinctAffectedTenants == 0)
            return IncidentScope.Platform;

        if (distinctAffectedTenants == 1)
            return IncidentScope.TenantSpecific;

        var totalActive = await _tenantCounter.GetActiveCountAsync(ct);

        if (totalActive > 0 && distinctAffectedTenants >= totalActive * 0.5)
            return IncidentScope.Platform;

        return IncidentScope.MultiTenant;
    }
}
