using MediatR;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Monitoring.Application.Commands.StartInvestigation;

public sealed class StartInvestigationCommandHandler : IRequestHandler<StartInvestigationCommand>
{
    private readonly IMonitoringRepository _repository;

    public StartInvestigationCommandHandler(IMonitoringRepository repository) => _repository = repository;

    public async Task Handle(StartInvestigationCommand request, CancellationToken cancellationToken)
    {
        var incident = await _repository.GetIncidentByIdAsync(request.IncidentId, cancellationToken)
            ?? throw new NotFoundException("Incident", request.IncidentId);

        incident.StartInvestigation();
        await _repository.SaveChangesAsync(cancellationToken);
    }
}
