using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;

namespace NGO.PMS.Monitoring.Application.Queries.GetSystemHealthSummary;

public sealed class GetSystemHealthSummaryQueryHandler
    : IRequestHandler<GetSystemHealthSummaryQuery, SystemHealthSummaryDto>
{
    private readonly ISystemHealthAggregator _aggregator;

    public GetSystemHealthSummaryQueryHandler(ISystemHealthAggregator aggregator) => _aggregator = aggregator;

    public Task<SystemHealthSummaryDto> Handle(
        GetSystemHealthSummaryQuery request,
        CancellationToken cancellationToken) =>
        _aggregator.GetSummaryAsync(cancellationToken);
}
