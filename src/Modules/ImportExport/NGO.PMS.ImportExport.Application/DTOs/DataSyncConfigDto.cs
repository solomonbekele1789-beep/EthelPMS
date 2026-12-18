namespace NGO.PMS.ImportExport.Application.DTOs;

public class DataSyncConfigDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public string SourceUrl { get; set; } = string.Empty;
    public string? FormId { get; set; }
    public bool HasApiKey { get; set; }
    public string TargetModule { get; set; } = string.Empty;
    public string TargetEntityType { get; set; } = string.Empty;
    public string MappingConfig { get; set; } = string.Empty;
    public string? SyncFrequency { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public long? LastSyncedSubmissionId { get; set; }
    public string? LastSyncStatus { get; set; }
    public string? LastSyncSummary { get; set; }
    public bool IsActive { get; set; }
}

public sealed record DataSyncRunResultDto(
    Guid ConfigId,
    string Status,
    int FetchedCount,
    int CreatedCount,
    int SkippedDuplicateCount,
    int FailedCount,
    long? HighestSubmissionId,
    string Summary,
    List<string> Errors);

public sealed record KoboFieldDescriptorDto(
    string Name,
    string Type,
    string? Label);

public sealed record KoboConnectionTestDto(
    bool Connected,
    string FormId,
    string? AssetName,
    int DeploymentSubmissionCount,
    string? Error,
    List<KoboFieldDescriptorDto> Fields);

public sealed record KoboSubmissionPreviewDto(
    string ExternalSubmissionId,
    DateTimeOffset? SubmissionTime,
    Dictionary<string, string?> RawFields,
    Dictionary<string, string?> MappedFields);
