using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;

namespace NGO.PMS.Monitoring.Application.Commands.AddIncidentNote;

public sealed record AddIncidentNoteCommand(Guid IncidentId, string Content) : IRequest<IncidentNoteDto>;
