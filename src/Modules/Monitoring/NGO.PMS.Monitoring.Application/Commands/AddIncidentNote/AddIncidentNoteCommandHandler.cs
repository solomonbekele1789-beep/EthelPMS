using MediatR;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.Monitoring.Application.Commands.AddIncidentNote;

public sealed class AddIncidentNoteCommandHandler : IRequestHandler<AddIncidentNoteCommand, IncidentNoteDto>
{
    private readonly IMonitoringRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public AddIncidentNoteCommandHandler(
        IMonitoringRepository repository,
        ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<IncidentNoteDto> Handle(AddIncidentNoteCommand request, CancellationToken cancellationToken)
    {
        var incident = await _repository.GetIncidentByIdAsync(request.IncidentId, cancellationToken)
            ?? throw new NotFoundException("Incident", request.IncidentId);

        var author = !string.IsNullOrWhiteSpace(_currentUser.FullName)
            ? _currentUser.FullName
            : _currentUser.Email;

        incident.AddNote(request.Content.Trim(), author);
        await _repository.SaveChangesAsync(cancellationToken);

        var added = incident.Notes.OrderByDescending(n => n.CreatedAt).First();
        return new IncidentNoteDto
        {
            Id = added.Id,
            Content = added.Content,
            CreatedBy = added.CreatedBy,
            CreatedAt = added.CreatedAt
        };
    }
}
