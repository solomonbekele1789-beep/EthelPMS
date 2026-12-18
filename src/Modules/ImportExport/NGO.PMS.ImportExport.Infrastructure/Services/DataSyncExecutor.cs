using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NGO.PMS.Contracts.Services;
using NGO.PMS.ImportExport.Application.Abstractions;
using NGO.PMS.ImportExport.Application.DTOs;
using NGO.PMS.ImportExport.Domain.Enums;
using NGO.PMS.SharedKernel.Exceptions;

namespace NGO.PMS.ImportExport.Infrastructure.Services;

public sealed class DataSyncExecutor : IDataSyncExecutor
{
    private readonly IImportExportDbContext _db;
    private readonly IKoboToolboxClient _koboClient;
    private readonly IReadOnlyDictionary<string, IKoboRecordIngestor> _ingestors;
    private readonly ILogger<DataSyncExecutor> _logger;

    public DataSyncExecutor(
        IImportExportDbContext db,
        IKoboToolboxClient koboClient,
        IEnumerable<IKoboRecordIngestor> ingestors,
        ILogger<DataSyncExecutor> logger)
    {
        _db = db;
        _koboClient = koboClient;
        _ingestors = ingestors.ToDictionary(i => i.TargetModule, StringComparer.OrdinalIgnoreCase);
        _logger = logger;
    }

    public async Task<KoboConnectionTestDto> TestConnectionAsync(Guid dataSyncConfigId, CancellationToken ct = default)
    {
        var config = await _db.DataSyncConfigs
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == dataSyncConfigId, ct)
            ?? throw new NotFoundException(nameof(Domain.Entities.DataSyncConfig), dataSyncConfigId);

        if (config.SourceType != DataSourceType.KoboToolbox)
        {
            return new KoboConnectionTestDto(
                false,
                config.FormId ?? string.Empty,
                null,
                0,
                $"Connection test currently supports KoboToolbox only (configured source: {config.SourceType}).",
                []);
        }

        var result = await _koboClient.TestConnectionAsync(config.SourceUrl, config.ApiKey, config.FormId, ct);
        return new KoboConnectionTestDto(
            result.Connected,
            result.ResolvedFormId,
            result.AssetName,
            result.SubmissionCount,
            result.Error,
            result.Fields.Select(f => new KoboFieldDescriptorDto(f.Name, f.Type, f.Label)).ToList());
    }

    public async Task<List<KoboSubmissionPreviewDto>> PreviewSubmissionsAsync(Guid dataSyncConfigId, int limit = 5, CancellationToken ct = default)
    {
        var config = await _db.DataSyncConfigs
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == dataSyncConfigId, ct)
            ?? throw new NotFoundException(nameof(Domain.Entities.DataSyncConfig), dataSyncConfigId);

        if (config.SourceType != DataSourceType.KoboToolbox)
            return [];

        var fetch = await _koboClient.FetchSubmissionsAsync(
            config.SourceUrl, config.ApiKey, config.FormId, afterSubmissionId: null, limit: limit, ct: ct);

        if (!fetch.Success)
            throw new BusinessRuleException(fetch.Error ?? "Failed to fetch preview submissions from KoboToolbox.");

        return fetch.Submissions
            .Select(s => new KoboSubmissionPreviewDto(
                s.ExternalId,
                s.SubmissionTime,
                s.Fields,
                KoboMappingHelper.MapSubmission(config.MappingConfig, s.Fields)))
            .ToList();
    }

    public async Task<DataSyncRunResultDto> ExecuteSyncAsync(Guid dataSyncConfigId, CancellationToken ct = default)
    {
        var config = await _db.DataSyncConfigs
            .FirstOrDefaultAsync(c => c.Id == dataSyncConfigId && c.IsActive, ct)
            ?? throw new NotFoundException(nameof(Domain.Entities.DataSyncConfig), dataSyncConfigId);

        if (config.SourceType != DataSourceType.KoboToolbox)
        {
            config.RecordSync(status: "Success", summary: $"Timestamp recorded for non-Kobo source '{config.SourceType}'.");
            await _db.SaveChangesAsync(ct);
            return new DataSyncRunResultDto(config.Id, "Success", 0, 0, 0, 0, config.LastSyncedSubmissionId, config.LastSyncSummary!, []);
        }

        var fetch = await _koboClient.FetchSubmissionsAsync(
            config.SourceUrl,
            config.ApiKey,
            config.FormId,
            config.LastSyncedSubmissionId,
            limit: 200,
            ct: ct);

        if (!fetch.Success)
        {
            var errSummary = $"Fetch failed: {fetch.Error}";
            config.RecordSync(status: "Failed", summary: errSummary);
            await _db.SaveChangesAsync(ct);
            return new DataSyncRunResultDto(config.Id, "Failed", 0, 0, 0, 0, config.LastSyncedSubmissionId, errSummary, [fetch.Error ?? "Unknown error"]);
        }

        return await IngestSubmissionsAsync(config, fetch.Submissions, ct);
    }

    public async Task<DataSyncRunResultDto> ProcessWebhookAsync(
        Guid dataSyncConfigId,
        string rawJsonPayload,
        string? providedSecret,
        CancellationToken ct = default)
    {
        var config = await _db.DataSyncConfigs
            .FirstOrDefaultAsync(c => c.Id == dataSyncConfigId && c.IsActive, ct)
            ?? throw new NotFoundException(nameof(Domain.Entities.DataSyncConfig), dataSyncConfigId);

        if (!string.IsNullOrWhiteSpace(config.ApiKey) &&
            !string.Equals(config.ApiKey.Trim(), providedSecret?.Trim(), StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Invalid KoboToolbox webhook secret.");
        }

        var records = new List<KoboSubmissionRecord>();
        using var doc = JsonDocument.Parse(rawJsonPayload);
        if (doc.RootElement.ValueKind == JsonValueKind.Object)
        {
            if (doc.RootElement.TryGetProperty("results", out var resultsElem) && resultsElem.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in resultsElem.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                        records.Add(KoboToolboxClient.ParseSubmissionElement(item));
                }
            }
            else
            {
                records.Add(KoboToolboxClient.ParseSubmissionElement(doc.RootElement));
            }
        }
        else if (doc.RootElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Object)
                    records.Add(KoboToolboxClient.ParseSubmissionElement(item));
            }
        }

        return await IngestSubmissionsAsync(config, records, ct);
    }

    private async Task<DataSyncRunResultDto> IngestSubmissionsAsync(
        Domain.Entities.DataSyncConfig config,
        List<KoboSubmissionRecord> submissions,
        CancellationToken ct)
    {
        if (!_ingestors.TryGetValue(config.TargetModule, out var ingestor))
        {
            var unsupported = $"No ingestor registered for target module '{config.TargetModule}'. Supported: {string.Join(", ", _ingestors.Keys)}.";
            config.RecordSync(status: "Failed", summary: unsupported);
            await _db.SaveChangesAsync(ct);
            return new DataSyncRunResultDto(config.Id, "Failed", submissions.Count, 0, 0, submissions.Count, config.LastSyncedSubmissionId, unsupported, [unsupported]);
        }

        int created = 0, skipped = 0, failed = 0;
        long? highestId = config.LastSyncedSubmissionId;
        var errors = new List<string>();

        foreach (var submission in submissions)
        {
            try
            {
                var mapped = KoboMappingHelper.MapSubmission(config.MappingConfig, submission.Fields);
                var ingestResult = await ingestor.IngestAsync(
                    new KoboIngestRequest(
                        config.OrganizationId,
                        config.Id,
                        config.TargetEntityType,
                        submission.ExternalId,
                        mapped,
                        submission.SubmissionTime),
                    ct);

                if (ingestResult.Created)
                    created++;
                else if (ingestResult.SkippedDuplicate)
                    skipped++;
                else
                {
                    failed++;
                    errors.Add($"Submission {submission.ExternalId}: {ingestResult.Message ?? "Skipped due to validation"}");
                }

                if (submission.NumericId.HasValue && (!highestId.HasValue || submission.NumericId.Value > highestId.Value))
                {
                    highestId = submission.NumericId.Value;
                }
            }
            catch (Exception ex)
            {
                failed++;
                var msg = $"Submission {submission.ExternalId}: {ex.Message}";
                errors.Add(msg);
                _logger.LogWarning(ex, "Error ingesting Kobo submission {SubmissionId} for config {ConfigId}", submission.ExternalId, config.Id);
            }
        }

        // Advance watermark only when zero failures occurred so failed rows are retried
        var watermarkToPersist = failed == 0 ? highestId : config.LastSyncedSubmissionId;
        var status = failed == 0 ? "Success" : (created + skipped > 0 ? "Partial" : "Failed");
        var summary = $"Fetched {submissions.Count}: {created} created, {skipped} skipped, {failed} failed.";

        config.RecordSync(watermarkToPersist, status, summary);
        await _db.SaveChangesAsync(ct);

        return new DataSyncRunResultDto(
            config.Id,
            status,
            submissions.Count,
            created,
            skipped,
            failed,
            watermarkToPersist,
            summary,
            errors.Take(20).ToList());
    }

    public async Task<Guid?> ResolveWebhookOrganizationIdAsync(Guid dataSyncConfigId, CancellationToken ct = default)
    {
        if (!_db.Database.IsRelational())
        {
            var match = await _db.DataSyncConfigs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(c => c.Id == dataSyncConfigId && c.IsActive && c.SourceType == DataSourceType.KoboToolbox)
                .Select(c => (Guid?)c.OrganizationId)
                .FirstOrDefaultAsync(ct);
            return match;
        }

        var conn = _db.Database.GetDbConnection();
        var openedHere = conn.State != ConnectionState.Open;
        if (openedHere) await conn.OpenAsync(ct);
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT importexport.get_kobo_config_organization_id(@p_id)";
            var param = cmd.CreateParameter();
            param.ParameterName = "@p_id";
            param.Value = dataSyncConfigId;
            cmd.Parameters.Add(param);

            var scalar = await cmd.ExecuteScalarAsync(ct);
            return scalar is Guid gid ? gid : null;
        }
        finally
        {
            if (openedHere) await conn.CloseAsync();
        }
    }

    public async Task<List<KoboScheduledSyncTarget>> GetScheduledKoboTargetsAsync(CancellationToken ct = default)
    {
        if (!_db.Database.IsRelational())
        {
            return await _db.DataSyncConfigs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(c => c.IsActive && c.SourceType == DataSourceType.KoboToolbox && !string.IsNullOrWhiteSpace(c.SyncFrequency))
                .Select(c => new KoboScheduledSyncTarget(c.Id, c.OrganizationId, c.SyncFrequency!, c.LastSyncAt))
                .ToListAsync(ct);
        }

        var list = new List<KoboScheduledSyncTarget>();
        var conn = _db.Database.GetDbConnection();
        var openedHere = conn.State != ConnectionState.Open;
        if (openedHere) await conn.OpenAsync(ct);
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT id, organization_id, sync_frequency, last_sync_at FROM importexport.get_active_kobo_sync_schedules()";
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var id = reader.GetGuid(0);
                var orgId = reader.GetGuid(1);
                var freq = reader.GetString(2);
                DateTime? lastSyncAt = reader.IsDBNull(3) ? null : reader.GetDateTime(3);
                list.Add(new KoboScheduledSyncTarget(id, orgId, freq, lastSyncAt));
            }
            return list;
        }
        finally
        {
            if (openedHere) await conn.CloseAsync();
        }
    }
}
