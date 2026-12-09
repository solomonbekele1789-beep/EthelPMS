using MediatR;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Monitoring.Application.Commands.AcknowledgeIncident;

public sealed class AcknowledgeIncidentCommandHandler : IRequestHandler<AcknowledgeIncidentCommand>
{
    private readonly IMonitoringRepository _repository;

    public AcknowledgeIncidentCommandHandler(IMonitoringRepository repository) => _repository = repository;

    public async Task Handle(AcknowledgeIncidentCommand request, CancellationToken cancellationToken)
    {
        var incident = await _repository.GetIncidentByIdAsync(request.IncidentId, cancellationToken)
            ?? throw new NotFoundException("Incident", request.IncidentId);

        incident.Acknowledge();
        await _repository.SaveChangesAsync(cancellationToken);
    }
}
