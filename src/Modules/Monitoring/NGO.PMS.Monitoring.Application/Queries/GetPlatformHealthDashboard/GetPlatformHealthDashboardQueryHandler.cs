using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Application.Queries.GetPlatformHealthDashboard;

public sealed class GetPlatformHealthDashboardQueryHandler
    : IRequestHandler<GetPlatformHealthDashboardQuery, PlatformHealthDashboardDto>
{
    private readonly ISystemHealthAggregator _aggregator;
    private readonly IMonitoringRepository _repository;

    public GetPlatformHealthDashboardQueryHandler(
        ISystemHealthAggregator aggregator,
        IMonitoringRepository repository)
    {
        _aggregator = aggregator;
        _repository = repository;
    }

    public async Task<PlatformHealthDashboardDto> Handle(
        GetPlatformHealthDashboardQuery request,
        CancellationToken cancellationToken)
    {
        var summary = await _aggregator.GetSummaryAsync(cancellationToken);
        var recentIncidents = await _repository.GetRecentIncidentsAsync(5, null, cancellationToken);
        var activeWarnings = await _repository.GetRecentIncidentsAsync(
            5,
            [IncidentSeverity.Medium, IncidentSeverity.Low],
            cancellationToken);
        var tenants = await _repository.GetTenantHealthAsync(cancellationToken);
        var totalOpen = await _repository.GetOpenIncidentCountAsync(cancellationToken);

        return new PlatformHealthDashboardDto
        {
            HealthSummary = summary,
            RecentIncidents = recentIncidents,
            ActiveWarnings = activeWarnings,
            UnhealthyTenants = tenants.Where(t => t.Status != "Healthy").ToList(),
            TotalOpenIncidents = totalOpen
        };
    }
}
