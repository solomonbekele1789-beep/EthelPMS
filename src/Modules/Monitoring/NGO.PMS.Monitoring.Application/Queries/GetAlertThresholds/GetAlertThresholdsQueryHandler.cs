using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;

namespace NGO.PMS.Monitoring.Application.Queries.GetAlertThresholds;

public sealed class GetAlertThresholdsQueryHandler
    : IRequestHandler<GetAlertThresholdsQuery, List<AlertThresholdDto>>
{
    private readonly IMonitoringRepository _repository;

    public GetAlertThresholdsQueryHandler(IMonitoringRepository repository) => _repository = repository;

    public async Task<List<AlertThresholdDto>> Handle(
        GetAlertThresholdsQuery request,
        CancellationToken cancellationToken)
    {
        var thresholds = await _repository.GetAlertThresholdsAsync(cancellationToken);
        return thresholds.Select(t => new AlertThresholdDto
        {
            Id = t.Id,
            MetricName = t.MetricName,
            WarningThreshold = t.WarningThreshold,
            CriticalThreshold = t.CriticalThreshold,
            EvaluationWindowMinutes = t.EvaluationWindowMinutes,
            ConsecutiveBreachesForIncident = t.ConsecutiveBreachesForIncident,
            ConsecutiveBreachesCurrent = t.ConsecutiveBreachesCurrent,
            IsEnabled = t.IsEnabled,
            UpdatedAt = t.UpdatedAt
        }).ToList();
    }
}
