using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.Services;
using NGO.PMS.Feedback.Application.Abstractions;
using NGO.PMS.Feedback.Domain.Entities;
using NGO.PMS.Feedback.Domain.Enums;

namespace NGO.PMS.Feedback.Infrastructure.Services;

public sealed class KoboFeedbackIngestor : IKoboRecordIngestor
{
    private readonly IFeedbackDbContext _db;

    public string TargetModule => "Feedback";

    public KoboFeedbackIngestor(IFeedbackDbContext db)
    {
        _db = db;
    }

    public async Task<KoboIngestItemResult> IngestAsync(KoboIngestRequest request, CancellationToken ct = default)
    {
        var fields = request.Fields;
        var rawDescription = GetString(fields, "description");
        if (string.IsNullOrWhiteSpace(rawDescription))
        {
            return new KoboIngestItemResult(false, false, null, "Mapped field 'description' is required.");
        }

        var marker = $"[kobo:{request.ExternalSubmissionId}]";
        var duplicate = await _db.FeedbackItems.AnyAsync(f => f.Description.Contains(marker), ct);
        if (duplicate)
        {
            return new KoboIngestItemResult(false, true, null, $"Feedback already ingested for submission {request.ExternalSubmissionId}.");
        }

        var type = ParseEnum(GetString(fields, "type"), FeedbackType.Complaint);
        var priority = ParseEnum(GetString(fields, "priority"), FeedbackPriority.Normal);
        var channel = ParseEnum(GetString(fields, "channel"), FeedbackChannel.Mobile);

        var submitterName = GetString(fields, "submitterName");
        var submitterContact = GetString(fields, "submitterContact");
        var location = GetString(fields, "location");
        var isAnonymous = ParseBool(GetString(fields, "isAnonymous"));
        var isConfidential = ParseBool(GetString(fields, "isConfidential"));

        Guid? projectId = Guid.TryParse(GetString(fields, "projectId"), out var pid) && pid != Guid.Empty ? pid : null;
        Guid? categoryId = Guid.TryParse(GetString(fields, "feedbackCategoryId"), out var cid) && cid != Guid.Empty ? cid : null;

        int slaResponseDays = 5, slaResolutionDays = 30;
        if (categoryId.HasValue)
        {
            var cat = await _db.FeedbackCategories.FirstOrDefaultAsync(c => c.Id == categoryId.Value, ct);
            if (cat is not null)
            {
                slaResponseDays = cat.SlaResponseDays;
                slaResolutionDays = cat.SlaResolutionDays;
            }
        }

        var count = await _db.FeedbackItems.CountAsync(ct);
        var referenceNumber = $"ETHEL-F-{(count + 1):D6}";

        var item = FeedbackItem.Create(
            referenceNumber,
            type,
            priority,
            channel,
            $"{rawDescription} {marker}",
            submitterName,
            submitterContact,
            submitterUserId: null,
            isAnonymous,
            isConfidential,
            location,
            projectId,
            categoryId,
            slaResponseDays,
            slaResolutionDays);

        _db.FeedbackItems.Add(item);
        await _db.SaveChangesAsync(ct);

        return new KoboIngestItemResult(true, false, item.Id.ToString());
    }

    private static string? GetString(IReadOnlyDictionary<string, string?> fields, string key)
        => fields.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val) ? val.Trim() : null;

    private static TEnum ParseEnum<TEnum>(string? raw, TEnum fallback) where TEnum : struct, Enum
        => !string.IsNullOrWhiteSpace(raw) && Enum.TryParse<TEnum>(raw.Trim(), true, out var parsed)
            ? parsed
            : fallback;

    private static bool ParseBool(string? raw)
        => string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase)
           || string.Equals(raw, "1", StringComparison.Ordinal)
           || string.Equals(raw, "yes", StringComparison.OrdinalIgnoreCase);
}
