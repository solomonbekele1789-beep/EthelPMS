using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;

namespace NGO.PMS.Monitoring.Application.Queries.GetIncidentDetail;

public sealed record GetIncidentDetailQuery(Guid IncidentId) : IRequest<IncidentDetailDto>;
