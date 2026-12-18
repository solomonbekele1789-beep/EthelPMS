using NGO.PMS.ImportExport.Application.DTOs;

namespace NGO.PMS.ImportExport.Application.Abstractions;

public interface IDataSyncExecutor
{
    Task<DataSyncRunResultDto> ExecuteSyncAsync(Guid dataSyncConfigId, CancellationToken ct = default);

    Task<KoboConnectionTestDto> TestConnectionAsync(Guid dataSyncConfigId, CancellationToken ct = default);

    Task<List<KoboSubmissionPreviewDto>> PreviewSubmissionsAsync(Guid dataSyncConfigId, int limit = 5, CancellationToken ct = default);

    Task<DataSyncRunResultDto> ProcessWebhookAsync(
        Guid dataSyncConfigId,
        string rawJsonPayload,
        string? providedSecret,
        CancellationToken ct = default);

    Task<Guid?> ResolveWebhookOrganizationIdAsync(Guid dataSyncConfigId, CancellationToken ct = default);

    Task<List<KoboScheduledSyncTarget>> GetScheduledKoboTargetsAsync(CancellationToken ct = default);
}

public sealed record KoboScheduledSyncTarget(
    Guid ConfigId,
    Guid OrganizationId,
    string SyncFrequency,
    DateTime? LastSyncAt);
