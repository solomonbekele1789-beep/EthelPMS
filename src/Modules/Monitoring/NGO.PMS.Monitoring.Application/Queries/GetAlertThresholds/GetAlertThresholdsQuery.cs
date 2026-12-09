using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;

namespace NGO.PMS.Monitoring.Application.Queries.GetAlertThresholds;

public sealed record GetAlertThresholdsQuery : IRequest<List<AlertThresholdDto>>;
