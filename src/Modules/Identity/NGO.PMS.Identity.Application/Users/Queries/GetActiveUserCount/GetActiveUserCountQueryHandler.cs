using MediatR;
using Microsoft.EntityFrameworkCore;

namespace NGO.PMS.Identity.Application.Users.Queries.GetActiveUserCount;

public sealed class GetActiveUserCountQueryHandler
    : IRequestHandler<GetActiveUserCountQuery, int>
{
    private readonly IIdentityDbContext _db;

    public GetActiveUserCountQueryHandler(IIdentityDbContext db)
        => _db = db;

    public Task<int> Handle(GetActiveUserCountQuery request, CancellationToken cancellationToken)
        => _db.Users.CountAsync(u => u.IsActive, cancellationToken);
}
