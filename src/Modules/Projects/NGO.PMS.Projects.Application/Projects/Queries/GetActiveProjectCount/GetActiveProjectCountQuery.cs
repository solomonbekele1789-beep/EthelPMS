using MediatR;

namespace NGO.PMS.Projects.Application.Projects.Queries.GetActiveProjectCount;

public sealed record GetActiveProjectCountQuery : IRequest<int>;
