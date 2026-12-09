using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;

namespace NGO.PMS.Monitoring.Application.Queries.GetSystemHealthSummary;

public sealed record GetSystemHealthSummaryQuery : IRequest<SystemHealthSummaryDto>;
