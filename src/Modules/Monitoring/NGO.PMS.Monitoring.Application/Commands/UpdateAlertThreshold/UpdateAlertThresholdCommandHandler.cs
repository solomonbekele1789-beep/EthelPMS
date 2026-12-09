using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Monitoring.Application.Commands.UpdateAlertThreshold;

public sealed class UpdateAlertThresholdCommandHandler
    : IRequestHandler<UpdateAlertThresholdCommand, AlertThresholdDto>
{
    private readonly IMonitoringRepository _repository;

    public UpdateAlertThresholdCommandHandler(IMonitoringRepository repository) => _repository = repository;

    public async Task<AlertThresholdDto> Handle(
        UpdateAlertThresholdCommand request,
        CancellationToken cancellationToken)
    {
        var threshold = await _repository.GetAlertThresholdByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("AlertThreshold", request.Id);

        threshold.Update(
            request.WarningThreshold,
            request.CriticalThreshold,
            request.EvaluationWindowMinutes,
            request.ConsecutiveBreachesForIncident,
            request.IsEnabled);

        await _repository.SaveChangesAsync(cancellationToken);

        return new AlertThresholdDto
        {
            Id = threshold.Id,
            MetricName = threshold.MetricName,
            WarningThreshold = threshold.WarningThreshold,
            CriticalThreshold = threshold.CriticalThreshold,
            EvaluationWindowMinutes = threshold.EvaluationWindowMinutes,
            ConsecutiveBreachesForIncident = threshold.ConsecutiveBreachesForIncident,
            ConsecutiveBreachesCurrent = threshold.ConsecutiveBreachesCurrent,
            IsEnabled = threshold.IsEnabled,
            UpdatedAt = threshold.UpdatedAt
        };
    }
}
