using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;

namespace NGO.PMS.Monitoring.Application.Queries.GetTenantHealth;

public sealed class GetTenantHealthQueryHandler
    : IRequestHandler<GetTenantHealthQuery, List<TenantHealthDto>>
{
    private readonly IMonitoringRepository _repository;

    public GetTenantHealthQueryHandler(IMonitoringRepository repository) => _repository = repository;

    public Task<List<TenantHealthDto>> Handle(
        GetTenantHealthQuery request,
        CancellationToken cancellationToken) =>
        _repository.GetTenantHealthAsync(cancellationToken);
}
