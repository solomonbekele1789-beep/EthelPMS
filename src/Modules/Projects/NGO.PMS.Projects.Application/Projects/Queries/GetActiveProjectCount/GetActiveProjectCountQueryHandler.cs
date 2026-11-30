using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Projects.Domain.Enums;

namespace NGO.PMS.Projects.Application.Projects.Queries.GetActiveProjectCount;

public sealed class GetActiveProjectCountQueryHandler
    : IRequestHandler<GetActiveProjectCountQuery, int>
{
    private readonly IProjectsDbContext _db;

    public GetActiveProjectCountQueryHandler(IProjectsDbContext db)
        => _db = db;

    public Task<int> Handle(GetActiveProjectCountQuery request, CancellationToken cancellationToken)
        => _db.Projects
              .CountAsync(
                  p => p.Status == ProjectStatus.Approved,
                  cancellationToken);
}
