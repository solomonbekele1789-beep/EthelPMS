using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Participants.Application.Abstractions;

namespace NGO.PMS.Participants.Application.Participants.Queries.GetTotalParticipantCount;

public sealed class GetTotalParticipantCountQueryHandler
    : IRequestHandler<GetTotalParticipantCountQuery, int>
{
    private readonly IParticipantsDbContext _db;

    public GetTotalParticipantCountQueryHandler(IParticipantsDbContext db)
        => _db = db;

    public Task<int> Handle(GetTotalParticipantCountQuery request, CancellationToken cancellationToken)
        => _db.Participants.CountAsync(cancellationToken);
}
