using MediatR;

namespace NGO.PMS.Monitoring.Application.Commands.AcknowledgeIncident;

public sealed record AcknowledgeIncidentCommand(Guid IncidentId) : IRequest;
