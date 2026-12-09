using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Monitoring.Application.Queries.GetIncidentDetail;

public sealed class GetIncidentDetailQueryHandler
    : IRequestHandler<GetIncidentDetailQuery, IncidentDetailDto>
{
    private readonly IMonitoringRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public GetIncidentDetailQueryHandler(
        IMonitoringRepository repository,
        ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<IncidentDetailDto> Handle(
        GetIncidentDetailQuery request,
        CancellationToken cancellationToken)
    {
        var includeStackTrace = _currentUser.Roles.Any(r =>
            string.Equals(r, "SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(r, "PlatformAdmin", StringComparison.OrdinalIgnoreCase));

        return await _repository.GetIncidentDetailAsync(request.IncidentId, includeStackTrace, cancellationToken)
            ?? throw new NotFoundException("Incident", request.IncidentId);
    }
}
