namespace NGO.PMS.SharedKernel.Domain;

/// <summary>
/// Ambient organization scope for background jobs and authenticated webhook handlers
/// so MultiTenantDbContext and TenantConnectionInterceptor enforce tenant isolation safely.
/// </summary>
public static class BackgroundOrganizationContext
{
    private static readonly AsyncLocal<Guid?> _currentOrgId = new();

    public static Guid? CurrentOrganizationId => _currentOrgId.Value;

    public static IDisposable Use(Guid organizationId)
    {
        var previous = _currentOrgId.Value;
        _currentOrgId.Value = organizationId;
        return new Scope(previous);
    }

    private sealed class Scope(Guid? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _currentOrgId.Value = previous;
        }
    }
}
