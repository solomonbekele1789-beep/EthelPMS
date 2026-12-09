using MediatR;

namespace NGO.PMS.Monitoring.Application.Commands.ResolveIncident;

public sealed record ResolveIncidentCommand(Guid IncidentId, string? ResolutionNote = null) : IRequest;
