using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;

namespace NGO.PMS.Monitoring.Application.Queries.GetTenantHealth;

public sealed record GetTenantHealthQuery : IRequest<List<TenantHealthDto>>;
