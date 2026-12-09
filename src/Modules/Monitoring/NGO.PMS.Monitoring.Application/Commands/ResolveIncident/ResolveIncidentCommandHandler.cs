using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Monitoring;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Monitoring.Application.Commands.ResolveIncident;

public sealed class ResolveIncidentCommandHandler : IRequestHandler<ResolveIncidentCommand>
{
    private readonly IMonitoringRepository _repository;
    private readonly ICurrentUserService _currentUser;
    private readonly IPublisher _publisher;
    private readonly ISuperAdminRecipientProvider _superAdminProvider;

    public ResolveIncidentCommandHandler(
        IMonitoringRepository repository,
        ICurrentUserService currentUser,
        IPublisher publisher,
        ISuperAdminRecipientProvider superAdminProvider)
    {
        _repository = repository;
        _currentUser = currentUser;
        _publisher = publisher;
        _superAdminProvider = superAdminProvider;
    }

    public async Task Handle(ResolveIncidentCommand request, CancellationToken cancellationToken)
    {
        var incident = await _repository.GetIncidentByIdAsync(request.IncidentId, cancellationToken)
            ?? throw new NotFoundException("Incident", request.IncidentId);

        incident.Resolve();

        if (!string.IsNullOrWhiteSpace(request.ResolutionNote))
        {
            var author = !string.IsNullOrWhiteSpace(_currentUser.FullName)
                ? _currentUser.FullName
                : _currentUser.Email;
            incident.AddNote($"[Resolution] {request.ResolutionNote.Trim()}", author);
        }

        await _repository.SaveChangesAsync(cancellationToken);

        var recipients = await _superAdminProvider.GetSuperAdminUserIdsAsync(cancellationToken);
        if (recipients.Count > 0)
        {
            await _publisher.Publish(new IncidentResolvedIntegrationEvent
            {
                OrganizationId = incident.OrganizationId ?? Guid.Empty,
                IncidentId = incident.Id,
                IncidentNumber = incident.IncidentNumber,
                Title = incident.Title,
                RecipientUserIds = recipients
            }, cancellationToken);
        }
    }
}
