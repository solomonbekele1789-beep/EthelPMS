using MediatR;

namespace NGO.PMS.Monitoring.Application.Commands.ReopenIncident;

public sealed record ReopenIncidentCommand(Guid IncidentId) : IRequest;
