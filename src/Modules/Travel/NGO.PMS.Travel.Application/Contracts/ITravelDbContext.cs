using Microsoft.EntityFrameworkCore;
using NGO.PMS.Travel.Domain.Entities;

namespace NGO.PMS.Travel.Application.Contracts;

public interface ITravelDbContext
{
    DbSet<PerDiemRate> PerDiemRates { get; }
    DbSet<TravelRequest> TravelRequests { get; }
    DbSet<TravelAdvance> TravelAdvances { get; }
    DbSet<ExpenseSettlement> ExpenseSettlements { get; }
    DbSet<SettlementLineItem> SettlementLineItems { get; }
    DbSet<MissionReport> MissionReports { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
