using MediatR;

namespace NGO.PMS.Tasks.Application.Queries.GetPendingTaskCount;

public sealed record GetPendingTaskCountQuery : IRequest<int>;
