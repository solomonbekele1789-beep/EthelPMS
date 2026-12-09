using MediatR;

namespace NGO.PMS.Monitoring.Application.Commands.StartInvestigation;

public sealed record StartInvestigationCommand(Guid IncidentId) : IRequest;
