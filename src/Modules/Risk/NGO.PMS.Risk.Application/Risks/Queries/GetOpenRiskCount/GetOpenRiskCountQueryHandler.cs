using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Risk.Application.Abstractions;
using NGO.PMS.Risk.Domain.Enums;

namespace NGO.PMS.Risk.Application.Risks.Queries.GetOpenRiskCount;

public sealed class GetOpenRiskCountQueryHandler
    : IRequestHandler<GetOpenRiskCountQuery, int>
{
    private readonly IRiskDbContext _db;

    public GetOpenRiskCountQueryHandler(IRiskDbContext db)
        => _db = db;

    public Task<int> Handle(GetOpenRiskCountQuery request, CancellationToken cancellationToken)
        => _db.Risks
              .CountAsync(
                  r => r.Status == RiskStatus.Identified
                      || r.Status == RiskStatus.Assessed
                      || r.Status == RiskStatus.Mitigating,
                  cancellationToken);
}
