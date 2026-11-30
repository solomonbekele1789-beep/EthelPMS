using NGO.PMS.FieldOps.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.FieldOps.Domain.Entities;

public class OfflineSyncBatch : AuditableEntity
{
    public Guid BatchId { get; private set; }
    public string DeviceId { get; private set; } = string.Empty;
    public Guid UserId { get; private set; }
    public EntityType EntityType { get; private set; }
    public string PayloadJson { get; private set; } = string.Empty;
    public DateTime ClientCreatedAt { get; private set; }
    public DateTime? SyncedAt { get; private set; }
    public SyncStatus SyncStatus { get; private set; }
    public string? ConflictDetails { get; private set; }
    public string? ErrorMessage { get; private set; }
    public Guid OrganizationId { get; private set; }

    private OfflineSyncBatch() { }

    public static OfflineSyncBatch Create(
        Guid batchId,
        string deviceId,
        Guid userId,
        EntityType entityType,
        string payloadJson,
        DateTime clientCreatedAt,
        Guid organizationId)
    {
        return new OfflineSyncBatch
        {
            Id = Guid.NewGuid(),
            BatchId = batchId,
            DeviceId = deviceId,
            UserId = userId,
            EntityType = entityType,
            PayloadJson = payloadJson,
            ClientCreatedAt = clientCreatedAt,
            SyncStatus = SyncStatus.Pending,
            OrganizationId = organizationId
        };
    }

    public void MarkAsApplied()
    {
        if (SyncStatus != SyncStatus.Pending)
            throw new InvalidOperationException("Only pending batches can be applied.");

        SyncStatus = SyncStatus.Applied;
        SyncedAt = DateTime.UtcNow;
    }

    public void MarkAsConflict(string conflictDetails)
    {
        SyncStatus = SyncStatus.Conflict;
        ConflictDetails = conflictDetails;
        SyncedAt = DateTime.UtcNow;
    }

    public void MarkAsFailed(string errorMessage)
    {
        SyncStatus = SyncStatus.Failed;
        ErrorMessage = errorMessage;
        SyncedAt = DateTime.UtcNow;
    }
}
