namespace NGO.PMS.Contracts.Services;

/// <summary>
/// Target-module ingestor contract for external data sync records (e.g., KoboToolbox submissions).
/// Defined in Contracts; implemented independently by target modules (Participants, MEAL, Feedback).
/// </summary>
public interface IKoboRecordIngestor
{
    /// <summary>
    /// Target module key (case-insensitive match with DataSyncConfig.TargetModule, e.g. "Participants", "MEAL", "Feedback").
    /// </summary>
    string TargetModule { get; }

    Task<KoboIngestItemResult> IngestAsync(KoboIngestRequest request, CancellationToken ct = default);
}

public sealed record KoboIngestRequest(
    Guid OrganizationId,
    Guid SyncConfigId,
    string TargetEntityType,
    string ExternalSubmissionId,
    IReadOnlyDictionary<string, string?> Fields,
    DateTimeOffset? SubmissionTime);

public sealed record KoboIngestItemResult(
    bool Created,
    bool SkippedDuplicate,
    string? EntityId,
    string? Message = null);
