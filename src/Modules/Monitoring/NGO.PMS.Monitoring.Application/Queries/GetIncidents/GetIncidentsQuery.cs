using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.SharedKernel.Api;

namespace NGO.PMS.Monitoring.Application.Queries.GetIncidents;

public sealed record GetIncidentsQuery : PaginatedQuery, IRequest<PagedResponse<IncidentSummaryDto>>
{
    public IncidentScope? Scope { get; init; }
    public IncidentSeverity[]? Severity { get; init; }
    public IncidentStatus[]? Status { get; init; }
    public string? Module { get; init; }
    public Guid? TenantId { get; init; }
    public DateTimeOffset? FromDate { get; init; }
    public DateTimeOffset? ToDate { get; init; }
    public string? SearchTerm { get; init; }
}
