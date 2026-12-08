using NGO.PMS.Monitoring.Application.DTOs;

namespace NGO.PMS.Monitoring.Application.Services;

public interface ISystemHealthAggregator
{
    Task<SystemHealthSummaryDto> GetSummaryAsync(CancellationToken ct);
}
