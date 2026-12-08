namespace NGO.PMS.Monitoring.Application.Services;

public interface IActiveTenantCounter
{
    Task<int> GetActiveCountAsync(CancellationToken ct);
}
