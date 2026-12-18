namespace NGO.PMS.ImportExport.Application.Abstractions;

public interface IKoboToolboxClient
{
    Task<KoboConnectionTestResult> TestConnectionAsync(
        string sourceUrl,
        string? apiKey,
        string? formId,
        CancellationToken ct = default);

    Task<KoboFetchResult> FetchSubmissionsAsync(
        string sourceUrl,
        string? apiKey,
        string? formId,
        long? afterSubmissionId = null,
        int limit = 200,
        CancellationToken ct = default);
}

public sealed record KoboFieldInfo(string Name, string Type, string? Label);

public sealed record KoboConnectionTestResult(
    bool Connected,
    string ResolvedFormId,
    string? AssetName,
    int SubmissionCount,
    string? Error,
    List<KoboFieldInfo> Fields);

public sealed record KoboSubmissionRecord(
    long? NumericId,
    string ExternalId,
    DateTimeOffset? SubmissionTime,
    Dictionary<string, string?> Fields);

public sealed record KoboFetchResult(
    bool Success,
    string? Error,
    List<KoboSubmissionRecord> Submissions);
