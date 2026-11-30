using Microsoft.EntityFrameworkCore;
using NGO.PMS.FieldOps.Domain.Entities;

namespace NGO.PMS.FieldOps.Application.Contracts;

public interface IFieldOpsDbContext
{
    DbSet<FieldVisit> FieldVisits { get; }
    DbSet<FieldVisitChecklistItem> FieldVisitChecklistItems { get; }
    DbSet<FieldReport> FieldReports { get; }
    DbSet<OfflineSyncBatch> OfflineSyncBatches { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
