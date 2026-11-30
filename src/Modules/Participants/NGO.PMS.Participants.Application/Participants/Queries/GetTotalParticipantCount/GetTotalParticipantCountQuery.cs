using MediatR;

namespace NGO.PMS.Participants.Application.Participants.Queries.GetTotalParticipantCount;

public sealed record GetTotalParticipantCountQuery : IRequest<int>;
