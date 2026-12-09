using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.SharedKernel.Api;

namespace NGO.PMS.Monitoring.Application.Queries.GetIncidents;

public sealed class GetIncidentsQueryHandler
    : IRequestHandler<GetIncidentsQuery, PagedResponse<IncidentSummaryDto>>
{
    private readonly IMonitoringRepository _repository;

    public GetIncidentsQueryHandler(IMonitoringRepository repository) => _repository = repository;

    public async Task<PagedResponse<IncidentSummaryDto>> Handle(
        GetIncidentsQuery request,
        CancellationToken cancellationToken)
    {
        var search = !string.IsNullOrWhiteSpace(request.SearchTerm)
            ? request.SearchTerm
            : request.Search;

        var filter = new IncidentQueryFilter(
            Scope: request.Scope,
            Severities: request.Severity,
            Statuses: request.Status,
            Module: request.Module,
            TenantId: request.TenantId,
            FromDate: request.FromDate,
            ToDate: request.ToDate,
            SearchTerm: search,
            SortBy: request.SortBy,
            IsDescending: string.IsNullOrWhiteSpace(request.SortBy) || request.IsDescending,
            Skip: request.Skip,
            Take: request.PageSize);

        var (items, totalCount) = await _repository.GetIncidentsPagedAsync(filter, cancellationToken);
        return PagedResponse<IncidentSummaryDto>.Ok(items, request.Page, request.PageSize, totalCount);
    }
}
