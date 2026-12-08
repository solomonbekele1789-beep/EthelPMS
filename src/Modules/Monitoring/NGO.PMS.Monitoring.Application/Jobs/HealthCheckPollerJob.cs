namespace NGO.PMS.Monitoring.Application.Jobs;

public class HealthCheckPollerJob
{
    public Task ExecuteAsync(CancellationToken ct) => Task.CompletedTask;
}
