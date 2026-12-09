using MediatR;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Monitoring.Application.Commands.AssignIncident;

public sealed class AssignIncidentCommandHandler : IRequestHandler<AssignIncidentCommand>
{
    private readonly IMonitoringRepository _repository;

    public AssignIncidentCommandHandler(IMonitoringRepository repository) => _repository = repository;

    public async Task Handle(AssignIncidentCommand request, CancellationToken cancellationToken)
    {
        var incident = await _repository.GetIncidentByIdAsync(request.IncidentId, cancellationToken)
            ?? throw new NotFoundException("Incident", request.IncidentId);

        incident.Assign(request.AssignedTo);
        await _repository.SaveChangesAsync(cancellationToken);
    }
}
