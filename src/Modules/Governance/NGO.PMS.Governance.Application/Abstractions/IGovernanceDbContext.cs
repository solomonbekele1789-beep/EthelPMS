using Microsoft.EntityFrameworkCore;
using NGO.PMS.Governance.Domain.Entities;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Governance.Application.Abstractions;

public interface IGovernanceDbContext
{
    DbSet<BoardMember> BoardMembers { get; }
    DbSet<GovernanceMeeting> GovernanceMeetings { get; }
    DbSet<BoardResolution> BoardResolutions { get; }
    DbSet<ActionItem> ActionItems { get; }
    DbSet<OrganizationalPolicy> OrganizationalPolicies { get; }
    DbSet<ComplianceFiling> ComplianceFilings { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
