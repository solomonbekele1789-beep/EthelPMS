using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;

namespace NGO.PMS.Monitoring.Application.Queries.GetPlatformHealthDashboard;

public sealed record GetPlatformHealthDashboardQuery : IRequest<PlatformHealthDashboardDto>;
