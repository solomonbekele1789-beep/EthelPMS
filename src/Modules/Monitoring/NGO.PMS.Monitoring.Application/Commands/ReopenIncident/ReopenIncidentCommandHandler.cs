using MediatR;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Monitoring.Application.Commands.ReopenIncident;

public sealed class ReopenIncidentCommandHandler : IRequestHandler<ReopenIncidentCommand>
{
    private readonly IMonitoringRepository _repository;

    public ReopenIncidentCommandHandler(IMonitoringRepository repository) => _repository = repository;

    public async Task Handle(ReopenIncidentCommand request, CancellationToken cancellationToken)
    {
        var incident = await _repository.GetIncidentByIdAsync(request.IncidentId, cancellationToken)
            ?? throw new NotFoundException("Incident", request.IncidentId);

        incident.Reopen();
        await _repository.SaveChangesAsync(cancellationToken);
    }
}
