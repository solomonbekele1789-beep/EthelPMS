using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.Services;
using NGO.PMS.MEAL.Application.Abstractions;
using NGO.PMS.MEAL.Domain.Entities;

namespace NGO.PMS.MEAL.Infrastructure.Services;

public sealed class KoboMealMeasurementIngestor : IKoboRecordIngestor
{
    private readonly IMealDbContext _db;

    public string TargetModule => "MEAL";

    public KoboMealMeasurementIngestor(IMealDbContext db)
    {
        _db = db;
    }

    public async Task<KoboIngestItemResult> IngestAsync(KoboIngestRequest request, CancellationToken ct = default)
    {
        var fields = request.Fields;

        Guid indicatorId = Guid.Empty;
        var indicatorIdRaw = GetString(fields, "mealIndicatorId");
        if (!Guid.TryParse(indicatorIdRaw, out indicatorId) || indicatorId == Guid.Empty)
        {
            var indicatorName = GetString(fields, "indicatorName");
            if (!string.IsNullOrWhiteSpace(indicatorName))
            {
                indicatorId = await _db.MealIndicators
                    .Where(i => i.Name == indicatorName)
                    .Select(i => i.Id)
                    .FirstOrDefaultAsync(ct);
            }
        }

        if (indicatorId == Guid.Empty)
        {
            return new KoboIngestItemResult(false, false, null, "A valid 'mealIndicatorId' (or matching 'indicatorName') is required in mapping/defaults.");
        }

        var valueRaw = GetString(fields, "value");
        if (!decimal.TryParse(valueRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
        {
            return new KoboIngestItemResult(false, false, null, "A numeric 'value' field mapping is required.");
        }

        var marker = $"[kobo:{request.ExternalSubmissionId}]";
        var duplicate = await _db.IndicatorMeasurements.AnyAsync(
            m => m.MealIndicatorId == indicatorId && m.Notes != null && m.Notes.Contains(marker),
            ct);

        if (duplicate)
        {
            return new KoboIngestItemResult(false, true, null, $"Measurement already recorded for submission {request.ExternalSubmissionId}.");
        }

        var measurementDate = request.SubmissionTime ?? DateTimeOffset.UtcNow;
        var dateRaw = GetString(fields, "measurementDate");
        if (!string.IsNullOrWhiteSpace(dateRaw) &&
            DateTimeOffset.TryParse(dateRaw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedDate))
        {
            measurementDate = parsedDate;
        }

        var period = GetString(fields, "period")
            ?? $"Q{((measurementDate.Month - 1) / 3) + 1} {measurementDate.Year}";

        decimal? male = decimal.TryParse(GetString(fields, "male"), NumberStyles.Number, CultureInfo.InvariantCulture, out var mVal)
            ? mVal
            : null;
        decimal? female = decimal.TryParse(GetString(fields, "female"), NumberStyles.Number, CultureInfo.InvariantCulture, out var fVal)
            ? fVal
            : null;

        var rawNotes = GetString(fields, "notes");
        var notes = string.IsNullOrWhiteSpace(rawNotes) ? marker : $"{rawNotes} {marker}";

        var measurement = IndicatorMeasurement.Create(
            indicatorId,
            period,
            value,
            measurementDate,
            request.OrganizationId,
            collectedByUserId: null,
            notes: notes,
            male: male,
            female: female);

        _db.IndicatorMeasurements.Add(measurement);
        await _db.SaveChangesAsync(ct);

        return new KoboIngestItemResult(true, false, measurement.Id.ToString());
    }

    private static string? GetString(IReadOnlyDictionary<string, string?> fields, string key)
        => fields.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val) ? val.Trim() : null;
}
