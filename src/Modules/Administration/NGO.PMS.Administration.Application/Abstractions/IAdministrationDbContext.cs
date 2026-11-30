using Microsoft.EntityFrameworkCore;
using NGO.PMS.Administration.Domain.Entities;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Administration.Application.Abstractions;

public interface IAdministrationDbContext
{
    DbSet<OfficeFacility> OfficeFacilities { get; }
    DbSet<OfficeSupplyItem> OfficeSupplyItems { get; }
    DbSet<AdminServiceRequest> AdminServiceRequests { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
