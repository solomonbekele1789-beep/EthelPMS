using MediatR;

namespace NGO.PMS.Monitoring.Application.Commands.AssignIncident;

public sealed record AssignIncidentCommand(Guid IncidentId, Guid AssignedTo) : IRequest;
