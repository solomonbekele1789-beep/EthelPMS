using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Documents.Application.Abstractions;
using NGO.PMS.Documents.Domain.Entities;

namespace NGO.PMS.Documents.Application.Queries;

public record GetExpiringContractsQuery(int DaysAhead = 30) : IRequest<List<ContractRecord>>;

public class GetExpiringContractsQueryHandler : IRequestHandler<GetExpiringContractsQuery, List<ContractRecord>>
{
    private readonly IDocumentsDbContext _db;

    public GetExpiringContractsQueryHandler(IDocumentsDbContext db)
    {
        _db = db;
    }

    public async Task<List<ContractRecord>> Handle(GetExpiringContractsQuery request, CancellationToken cancellationToken)
    {
        var expiryThreshold = DateTime.UtcNow.AddDays(request.DaysAhead);

        var contracts = await _db.ContractRecords
            .Where(c => c.Status == "Active" &&
                       c.EndDate >= DateTime.UtcNow &&
                       c.EndDate <= expiryThreshold)
            .OrderBy(c => c.EndDate)
            .ToListAsync(cancellationToken);

        return contracts;
    }
}
