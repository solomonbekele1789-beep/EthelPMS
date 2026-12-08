using System.Diagnostics;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Enums;
using OpenTelemetry;

namespace NGO.PMS.Monitoring.Infrastructure.OTel;

public sealed class MonitoringActivityProcessor : BaseProcessor<Activity>
{
    private readonly IEventIngestionChannel _channel;
    private static readonly TimeSpan SlowSpanThreshold = TimeSpan.FromSeconds(2);

    public MonitoringActivityProcessor(IEventIngestionChannel channel)
        => _channel = channel;

    public override void OnEnd(Activity activity)
    {
        try
        {
            if (activity.Status == ActivityStatusCode.Error) return;
            if (activity.Duration <= SlowSpanThreshold) return;
            if (activity.OperationName.Contains("health", StringComparison.OrdinalIgnoreCase)) return;

            var tenantIdStr = activity.GetBaggageItem("tenant.id");
            Guid? tenantId = Guid.TryParse(tenantIdStr, out var tid) ? tid : null;

            var module = ExtractModule(activity);
            var fingerprint = ErrorFingerprinter.Compute("SlowSpan", module,
                activity.GetTagItem("http.route") as string);

            var dto = new SystemEventDto
            {
                TenantId = tenantId,
                Fingerprint = fingerprint,
                EventCategory = SystemEventCategory.SlowQuery,
                Severity = IncidentSeverity.Low,
                TraceId = activity.TraceId.ToString(),
                SpanId = activity.SpanId.ToString(),
                Module = module,
                Endpoint = activity.GetTagItem("http.route") as string
                        ?? activity.GetTagItem("url.path") as string,
                HttpStatusCode = int.TryParse(
                    activity.GetTagItem("http.response.status_code") as string, out var sc)
                    ? sc : null,
                ErrorMessage = $"Slow span: {activity.OperationName} took {activity.Duration.TotalSeconds:F2}s",
                OccurredAt = DateTimeOffset.UtcNow
            };

            _channel.TryWrite(dto);
        }
        catch
        {
            // Monitoring must never throw into OTel pipeline
        }
    }

    private static string ExtractModule(Activity activity)
    {
        var parts = activity.OperationName.Split(['/', '.', ' '], StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0] : "Unknown";
    }
}
