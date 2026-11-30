using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Tasks.Application.Abstractions;
using NGO.PMS.Tasks.Domain.Enums;

namespace NGO.PMS.Tasks.Application.Queries.GetPendingTaskCount;

public sealed class GetPendingTaskCountQueryHandler
    : IRequestHandler<GetPendingTaskCountQuery, int>
{
    private readonly ITasksDbContext _db;

    public GetPendingTaskCountQueryHandler(ITasksDbContext db)
        => _db = db;

    public Task<int> Handle(GetPendingTaskCountQuery request, CancellationToken cancellationToken)
        => _db.TaskItems
              .CountAsync(
                  t => t.Status == TaskItemStatus.ToDo
                      || t.Status == TaskItemStatus.InProgress
                      || t.Status == TaskItemStatus.InReview,
                  cancellationToken);
}
