using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;

namespace NGO.PMS.Monitoring.Application.Commands.UpdateAlertThreshold;

public sealed record UpdateAlertThresholdCommand(
    Guid Id,
    decimal WarningThreshold,
    decimal CriticalThreshold,
    int EvaluationWindowMinutes,
    int ConsecutiveBreachesForIncident,
    bool IsEnabled) : IRequest<AlertThresholdDto>;
