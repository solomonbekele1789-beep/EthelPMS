using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;
using NGO.PMS.Training.Application.Abstractions;
using NGO.PMS.Training.Domain.Entities;

namespace NGO.PMS.Training.Application.Commands.RegisterParticipant;

public class RegisterParticipantCommandHandler : IRequestHandler<RegisterParticipantCommand, Guid>
{
    private readonly ITrainingDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public RegisterParticipantCommandHandler(ITrainingDbContext db, ICurrentUserService currentUser)
    { _db = db; _currentUser = currentUser; }

    public async Task<Guid> Handle(RegisterParticipantCommand request, CancellationToken ct)
    {
        var session = await _db.TrainingSessions
            .FirstOrDefaultAsync(s => s.Id == request.TrainingSessionId
                && s.OrganizationId == _currentUser.OrganizationId, ct)
            ?? throw new NotFoundException(nameof(TrainingSession), request.TrainingSessionId);

        // Prevent duplicate registration for identified participants.
        // The DB unique constraint on (organization_id, training_session_id, participant_id)
        // is the final safety net; this check provides a friendly error first.
        if (request.ParticipantId.HasValue)
        {
            var alreadyRegistered = await _db.TrainingParticipants
                .AnyAsync(p => p.TrainingSessionId == request.TrainingSessionId
                    && p.ParticipantId == request.ParticipantId
                    && p.OrganizationId == _currentUser.OrganizationId, ct);

            if (alreadyRegistered)
                throw new ConflictException(
                    $"Participant is already registered for this training session.",
                    "DUPLICATE_REGISTRATION");
        }

        // Check capacity before inserting; count is re-verified by the DB constraint.
        if (session.MaxParticipants.HasValue)
        {
            var currentCount = await _db.TrainingParticipants
                .CountAsync(p => p.TrainingSessionId == request.TrainingSessionId
                    && p.OrganizationId == _currentUser.OrganizationId, ct);

            if (currentCount >= session.MaxParticipants.Value)
                throw new BusinessRuleException(
                    $"Training session has reached its maximum capacity of {session.MaxParticipants.Value} participants.");
        }

        var participant = TrainingParticipant.Create(
            _currentUser.OrganizationId,
            request.TrainingSessionId, request.FullName, request.ParticipantId);

        _db.TrainingParticipants.Add(participant);
        await _db.SaveChangesAsync(ct);
        return participant.Id;
    }
}
