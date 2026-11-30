using MediatR;

namespace NGO.PMS.Identity.Application.Users.Queries.GetActiveUserCount;

public sealed record GetActiveUserCountQuery : IRequest<int>;
