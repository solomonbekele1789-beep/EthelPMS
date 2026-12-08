# EthelPMS — Monitoring Module Backend Plan

**Version:** 1.0
**Date:** December 8, 2026
**Module:** Monitoring
**Schema:** `monitoring`
**Phase:** Cross-cutting (post Phase 12 security audit)

> Covers: OTel instrumentation, ingestion channel, incident correlation, health checks, proactive thresholds, Monitoring API.
> Prerequisites: All existing modules deployed, security audit (Sprint 1–8) complete.
> Cross-references: `shared/MULTI-TENANCY.md`, `monitoring/MONITORING-MASTER-PLAN.md`

---

## 1. Architecture Decisions

### Why no RLS on the monitoring schema

The `monitoring` schema is cross-tenant by design. SuperAdmin must see incidents that span all tenants. Applying Finbuckle's tenant filter here would prevent platform-wide and multi-tenant incident queries. The `MonitoringDbContext` has no `ICurrentUserService` injection and is never used in the standard request pipeline — only by Hangfire jobs and monitoring controllers (which require `monitoring.health.view` / `monitoring.incidents.view` permissions limited to SuperAdmin).

### Why a bounded channel instead of direct DB writes

The ingestion channel decouples the write path from every request handler. If the DB is slow, events are queued in memory and drained asynchronously. This guarantees monitoring never adds latency to production requests. If the channel reaches capacity (10,000 items), new events are dropped rather than blocking — monitoring degrading gracefully is preferable to impacting end users.

### Why tail-based sampling

Head-based sampling (decide before execution) would miss errors that only manifest at span completion. Tail-based sampling (decide in `OnEnd`) lets the processor inspect the full activity — status code, exception, duration — and capture only what's actionable. This keeps `system_events` volume low even at scale.

---

## 2. NuGet Packages

Add to `Directory.Build.props`:

```xml
<PropertyGroup>
  <OTelVersion>1.11.2</OTelVersion>
  <OTelAspNetCoreVersion>1.11.2</OTelAspNetCoreVersion>
</PropertyGroup>

<!-- In Monitoring.Infrastructure ItemGroup -->
<PackageReference Include="OpenTelemetry.Extensions.Hosting" Version="$(OTelVersion)" />
<PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="$(OTelAspNetCoreVersion)" />
<PackageReference Include="OpenTelemetry.Instrumentation.EntityFrameworkCore" Version="$(OTelAspNetCoreVersion)" />
<PackageReference Include="OpenTelemetry.Instrumentation.Http" Version="$(OTelAspNetCoreVersion)" />
<PackageReference Include="OpenTelemetry.Extensions.Logging" Version="$(OTelVersion)" />
```

---

## 3. Domain Entities

### 3.1 SystemEvent

```csharp
// src/Modules/Monitoring/NGO.PMS.Monitoring.Domain/Entities/SystemEvent.cs
namespace NGO.PMS.Monitoring.Domain.Entities;

public class SystemEvent
{
    public Guid Id { get; private set; }
    public Guid? TenantId { get; private set; }           // NULL = platform-level
    public string Fingerprint { get; private set; } = string.Empty;
    public SystemEventCategory EventCategory { get; private set; }
    public IncidentSeverity Severity { get; private set; }
    public string TraceId { get; private set; } = string.Empty;
    public string SpanId { get; private set; } = string.Empty;
    public Guid? CorrelationId { get; private set; }
    public string Module { get; private set; } = string.Empty;
    public string? Endpoint { get; private set; }
    public int? HttpStatusCode { get; private set; }
    public string? ExceptionType { get; private set; }
    public string? ErrorCode { get; private set; }
    public string ErrorMessage { get; private set; } = string.Empty;
    public string? StackTrace { get; private set; }       // redacted at API layer
    public bool IsProcessed { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    private SystemEvent() { }

    public static SystemEvent Create(
        Guid? tenantId, string fingerprint, SystemEventCategory category,
        IncidentSeverity severity, string traceId, string spanId, Guid? correlationId,
        string module, string? endpoint, int? httpStatusCode,
        string? exceptionType, string? errorCode, string errorMessage,
        string? stackTrace, DateTimeOffset occurredAt)
    {
        return new SystemEvent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Fingerprint = fingerprint,
            EventCategory = category,
            Severity = severity,
            TraceId = traceId,
            SpanId = spanId,
            CorrelationId = correlationId,
            Module = module,
            Endpoint = endpoint,
            HttpStatusCode = httpStatusCode,
            ExceptionType = exceptionType,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage.Length > 2000 ? errorMessage[..2000] : errorMessage,
            StackTrace = stackTrace,
            IsProcessed = false,
            OccurredAt = occurredAt
        };
    }

    public void MarkProcessed() => IsProcessed = true;
}
```

### 3.2 Incident

```csharp
// src/Modules/Monitoring/NGO.PMS.Monitoring.Domain/Entities/Incident.cs
namespace NGO.PMS.Monitoring.Domain.Entities;

public class Incident
{
    public Guid Id { get; private set; }
    public int IncidentNumber { get; private set; }   // sequence: INC-0001
    public string Title { get; private set; } = string.Empty;
    public IncidentScope Scope { get; private set; }
    public IncidentSeverity Severity { get; private set; }
    public IncidentStatus Status { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string? AffectedModule { get; private set; }
    public string? AffectedEndpoint { get; private set; }
    public string? PrimaryErrorCode { get; private set; }
    public string? PrimaryExceptionType { get; private set; }
    public string? ErrorDescription { get; private set; }
    public string? SuspectedRootCause { get; private set; }
    public string? EmergencyRecommendation { get; private set; }
    public string? PermanentRecommendation { get; private set; }
    public DateTimeOffset FirstOccurrenceAt { get; private set; }
    public DateTimeOffset LastOccurrenceAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public int OccurrenceCount { get; private set; }
    public int AffectedTenantCount { get; private set; }
    public Guid? AssignedTo { get; private set; }
    public DateTimeOffset? AcknowledgedAt { get; private set; }
    public string Fingerprint { get; private set; } = string.Empty;
    public Guid? OrganizationId { get; private set; }   // NULL for platform/multi-tenant
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<IncidentOccurrence> _occurrences = [];
    private readonly List<IncidentNote> _notes = [];
    public IReadOnlyCollection<IncidentOccurrence> Occurrences => _occurrences;
    public IReadOnlyCollection<IncidentNote> Notes => _notes;

    private Incident() { }

    public static Incident Create(
        string title, IncidentScope scope, IncidentSeverity severity, string category,
        string fingerprint, string? module, string? endpoint,
        string? exceptionType, string? errorCode, string? description,
        string? rootCause, string? emergencyFix, string? permanentFix,
        DateTimeOffset firstOccurrence, Guid? organizationId)
    {
        return new Incident
        {
            Id = Guid.NewGuid(),
            Title = title,
            Scope = scope,
            Severity = severity,
            Status = IncidentStatus.New,
            Category = category,
            Fingerprint = fingerprint,
            AffectedModule = module,
            AffectedEndpoint = endpoint,
            PrimaryExceptionType = exceptionType,
            PrimaryErrorCode = errorCode,
            ErrorDescription = description,
            SuspectedRootCause = rootCause,
            EmergencyRecommendation = emergencyFix,
            PermanentRecommendation = permanentFix,
            FirstOccurrenceAt = firstOccurrence,
            LastOccurrenceAt = firstOccurrence,
            OccurrenceCount = 1,
            AffectedTenantCount = 0,
            OrganizationId = organizationId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Acknowledge()
    {
        if (Status == IncidentStatus.Resolved)
            throw new InvalidOperationException("Cannot acknowledge a resolved incident.");
        Status = IncidentStatus.Acknowledged;
        AcknowledgedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Assign(Guid userId)
    {
        AssignedTo = userId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void StartInvestigation()
    {
        Status = IncidentStatus.Investigating;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Resolve()
    {
        Status = IncidentStatus.Resolved;
        ResolvedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reopen()
    {
        Status = IncidentStatus.Reopened;
        ResolvedAt = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void RecordOccurrence(SystemEvent evt, int distinctTenantCount)
    {
        _occurrences.Add(IncidentOccurrence.Create(Id, evt.Id, evt.TenantId, evt.OccurredAt));
        OccurrenceCount++;
        AffectedTenantCount = distinctTenantCount;
        LastOccurrenceAt = evt.OccurredAt;
        UpdatedAt = DateTimeOffset.UtcNow;
        if (Status == IncidentStatus.Resolved)
            Reopen();
    }

    public void AddNote(string content, string createdBy)
        => _notes.Add(IncidentNote.Create(Id, content, createdBy));
}
```

---

## 4. OTel Configuration in Program.cs

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation(options =>
        {
            options.RecordException = true;
            options.Filter = ctx => ctx.Request.Path != "/health"
                                 && ctx.Request.Path != "/health/ready"
                                 && ctx.Request.Path != "/health/live";
        })
        .AddEntityFrameworkCoreInstrumentation(options =>
        {
            options.SetDbStatementForText = false;  // prevent SQL in telemetry
        })
        .AddHttpClientInstrumentation()
        .AddProcessor<MonitoringActivityProcessor>())
    .WithLogging(logging => logging
        .AddProcessor(new MonitoringLogProcessor(
            sp.GetRequiredService<IEventIngestionChannel>())))
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation());
```

---

## 5. Ingestion Channel

```csharp
// src/Modules/Monitoring/NGO.PMS.Monitoring.Infrastructure/Channels/EventIngestionChannel.cs
using System.Threading.Channels;

namespace NGO.PMS.Monitoring.Infrastructure.Channels;

public sealed class EventIngestionChannel : IEventIngestionChannel
{
    private readonly Channel<SystemEventDto> _channel;

    public EventIngestionChannel()
    {
        _channel = Channel.CreateBounded<SystemEventDto>(new BoundedChannelOptions(10_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public bool TryWrite(SystemEventDto dto) => _channel.Writer.TryWrite(dto);

    public ChannelReader<SystemEventDto> Reader => _channel.Reader;
}
```

---

## 6. MonitoringActivityProcessor (tail-based sampling)

```csharp
// src/Modules/Monitoring/NGO.PMS.Monitoring.Infrastructure/OTel/MonitoringActivityProcessor.cs
using System.Diagnostics;
using OpenTelemetry;

namespace NGO.PMS.Monitoring.Infrastructure.OTel;

public sealed class MonitoringActivityProcessor : BaseProcessor<Activity>
{
    private readonly IEventIngestionChannel _channel;
    private readonly IServiceProvider _serviceProvider;
    private static readonly TimeSpan SlowSpanThreshold = TimeSpan.FromSeconds(2);

    public MonitoringActivityProcessor(
        IEventIngestionChannel channel,
        IServiceProvider serviceProvider)
    {
        _channel = channel;
        _serviceProvider = serviceProvider;
    }

    public override void OnEnd(Activity activity)
    {
        // Never block; if we can't process, skip silently
        try
        {
            if (!ShouldCapture(activity)) return;

            var tenantId = GetTenantId(activity);
            var dto = MapToDto(activity, tenantId);
            _channel.TryWrite(dto);
        }
        catch
        {
            // Monitoring must never throw into caller
        }
    }

    private static bool ShouldCapture(Activity activity)
    {
        if (activity.Status == ActivityStatusCode.Error) return true;
        if (activity.Duration > SlowSpanThreshold) return true;

        var statusCode = activity.GetTagItem("http.response.status_code") as string;
        if (statusCode != null && int.TryParse(statusCode, out var code) && code >= 400)
            return true;

        return false;
    }

    private Guid? GetTenantId(Activity activity)
    {
        var tenantIdStr = Baggage.GetBaggage("tenant.id");
        return Guid.TryParse(tenantIdStr, out var tenantId) ? tenantId : null;
    }

    private static SystemEventDto MapToDto(Activity activity, Guid? tenantId)
    {
        var exceptionEvent = activity.Events
            .FirstOrDefault(e => e.Name == "exception");

        return new SystemEventDto
        {
            TenantId = tenantId,
            TraceId = activity.TraceId.ToString(),
            SpanId = activity.SpanId.ToString(),
            Module = ExtractModule(activity),
            Endpoint = activity.GetTagItem("http.route") as string
                    ?? activity.GetTagItem("url.path") as string,
            HttpStatusCode = int.TryParse(
                activity.GetTagItem("http.response.status_code") as string, out var sc)
                ? sc : null,
            ExceptionType = exceptionEvent.Tags
                .FirstOrDefault(t => t.Key == "exception.type").Value as string,
            ErrorMessage = exceptionEvent.Tags
                .FirstOrDefault(t => t.Key == "exception.message").Value as string
                ?? activity.StatusDescription ?? string.Empty,
            StackTrace = exceptionEvent.Tags
                .FirstOrDefault(t => t.Key == "exception.stacktrace").Value as string,
            OccurredAt = DateTimeOffset.UtcNow,
            EventCategory = activity.Duration > TimeSpan.FromSeconds(2)
                ? SystemEventCategory.SlowQuery
                : SystemEventCategory.Exception
        };
    }

    private static string ExtractModule(Activity activity)
    {
        // Extract from operation name: "POST Projects/Create" → "Projects"
        var parts = activity.OperationName.Split('/');
        return parts.Length > 0 ? parts[0] : "Unknown";
    }
}
```

---

## 7. CorrelateEventsJob

```csharp
// src/Modules/Monitoring/NGO.PMS.Monitoring.Application/Jobs/CorrelateEventsJob.cs
namespace NGO.PMS.Monitoring.Application.Jobs;

public class CorrelateEventsJob
{
    private readonly MonitoringDbContext _db;
    private readonly ErrorFingerprinter _fingerprinter;
    private readonly ScopeClassifier _scopeClassifier;
    private readonly SeverityClassifier _severityClassifier;
    private readonly RecommendationEngine _recommendations;

    public async Task ExecuteAsync(CancellationToken ct)
    {
        var unprocessed = await _db.SystemEvents
            .Where(e => !e.IsProcessed)
            .OrderBy(e => e.OccurredAt)
            .Take(500)
            .ToListAsync(ct);

        if (unprocessed.Count == 0) return;

        var grouped = unprocessed.GroupBy(e => e.Fingerprint);

        foreach (var group in grouped)
        {
            var events = group.ToList();
            var representative = events.First();

            var distinctTenants = events
                .Where(e => e.TenantId.HasValue)
                .Select(e => e.TenantId!.Value)
                .Distinct()
                .Count();

            var scope = await _scopeClassifier.ClassifyAsync(group.Key, distinctTenants, ct);
            var existingIncident = await _db.Incidents
                .FirstOrDefaultAsync(i => i.Fingerprint == group.Key
                    && i.Status != IncidentStatus.Resolved, ct);

            if (existingIncident is null)
            {
                var severity = _severityClassifier.Classify(representative);
                var (emergency, permanent) = _recommendations.GetRecommendations(representative);

                var incident = Incident.Create(
                    title: BuildTitle(representative),
                    scope: scope,
                    severity: severity,
                    category: representative.EventCategory.ToString(),
                    fingerprint: group.Key,
                    module: representative.Module,
                    endpoint: representative.Endpoint,
                    exceptionType: representative.ExceptionType,
                    errorCode: representative.ErrorCode,
                    description: representative.ErrorMessage,
                    rootCause: null,
                    emergencyFix: emergency,
                    permanentFix: permanent,
                    firstOccurrence: representative.OccurredAt,
                    organizationId: scope == IncidentScope.TenantSpecific
                        ? representative.TenantId : null
                );

                foreach (var evt in events)
                    incident.RecordOccurrence(evt, distinctTenants);

                _db.Incidents.Add(incident);
            }
            else
            {
                foreach (var evt in events)
                    existingIncident.RecordOccurrence(evt, distinctTenants);
            }

            foreach (var evt in events)
                evt.MarkProcessed();
        }

        await _db.SaveChangesAsync(ct);
    }

    private static string BuildTitle(SystemEvent evt)
    {
        if (!string.IsNullOrEmpty(evt.ExceptionType))
            return $"{evt.ExceptionType.Split('.').Last()} in {evt.Module}";
        if (evt.HttpStatusCode.HasValue)
            return $"HTTP {evt.HttpStatusCode} on {evt.Endpoint ?? evt.Module}";
        return $"{evt.EventCategory} in {evt.Module}";
    }
}
```

---

## 8. DbUp Migration 0044

```sql
-- 0044_monitoring_schema.sql
CREATE SCHEMA IF NOT EXISTS monitoring;

-- Raw captured telemetry (short retention: 30 days)
CREATE TABLE IF NOT EXISTS monitoring.system_events (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id UUID,
    fingerprint VARCHAR(32) NOT NULL,
    event_category VARCHAR(50) NOT NULL,
    severity VARCHAR(20) NOT NULL,
    trace_id VARCHAR(32),
    span_id VARCHAR(16),
    correlation_id UUID,
    module VARCHAR(100) NOT NULL,
    endpoint VARCHAR(500),
    http_status_code INT,
    exception_type VARCHAR(500),
    error_code VARCHAR(100),
    error_message TEXT NOT NULL,
    stack_trace TEXT,
    is_processed BOOLEAN NOT NULL DEFAULT FALSE,
    occurred_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX ix_system_events_fingerprint_unprocessed
    ON monitoring.system_events (fingerprint) WHERE is_processed = FALSE;
CREATE INDEX ix_system_events_occurred_at
    ON monitoring.system_events (occurred_at DESC);
CREATE INDEX ix_system_events_tenant_id
    ON monitoring.system_events (tenant_id) WHERE tenant_id IS NOT NULL;

-- Grouped, lifecycle-managed incidents (permanent retention)
CREATE SEQUENCE IF NOT EXISTS monitoring.incident_number_seq START 1;

CREATE TABLE IF NOT EXISTS monitoring.incidents (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    incident_number INT NOT NULL DEFAULT nextval('monitoring.incident_number_seq'),
    title VARCHAR(500) NOT NULL,
    scope VARCHAR(30) NOT NULL,
    severity VARCHAR(20) NOT NULL,
    status VARCHAR(30) NOT NULL DEFAULT 'New',
    category VARCHAR(50) NOT NULL,
    affected_module VARCHAR(100),
    affected_endpoint VARCHAR(500),
    primary_error_code VARCHAR(100),
    primary_exception_type VARCHAR(500),
    error_description TEXT,
    suspected_root_cause TEXT,
    emergency_recommendation TEXT,
    permanent_recommendation TEXT,
    first_occurrence_at TIMESTAMPTZ NOT NULL,
    last_occurrence_at TIMESTAMPTZ NOT NULL,
    resolved_at TIMESTAMPTZ,
    occurrence_count INT NOT NULL DEFAULT 1,
    affected_tenant_count INT NOT NULL DEFAULT 0,
    assigned_to UUID,
    acknowledged_at TIMESTAMPTZ,
    fingerprint VARCHAR(32) NOT NULL,
    organization_id UUID,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE UNIQUE INDEX uq_incidents_number ON monitoring.incidents (incident_number);
CREATE INDEX ix_incidents_fingerprint ON monitoring.incidents (fingerprint);
CREATE INDEX ix_incidents_status_severity ON monitoring.incidents (status, severity);
CREATE INDEX ix_incidents_last_occurrence ON monitoring.incidents (last_occurrence_at DESC);

-- Occurrence links
CREATE TABLE IF NOT EXISTS monitoring.incident_occurrences (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    incident_id UUID NOT NULL REFERENCES monitoring.incidents(id) ON DELETE CASCADE,
    system_event_id UUID NOT NULL REFERENCES monitoring.system_events(id) ON DELETE CASCADE,
    tenant_id UUID,
    occurred_at TIMESTAMPTZ NOT NULL
);
CREATE INDEX ix_incident_occurrences_incident ON monitoring.incident_occurrences (incident_id);

-- Investigation notes
CREATE TABLE IF NOT EXISTS monitoring.incident_notes (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    incident_id UUID NOT NULL REFERENCES monitoring.incidents(id) ON DELETE CASCADE,
    content TEXT NOT NULL,
    created_by VARCHAR(200) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX ix_incident_notes_incident ON monitoring.incident_notes (incident_id);

-- Health check snapshots
CREATE TABLE IF NOT EXISTS monitoring.health_check_results (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    check_name VARCHAR(100) NOT NULL,
    check_type VARCHAR(50) NOT NULL,
    status VARCHAR(20) NOT NULL,
    description TEXT,
    duration_ms INT,
    previous_status VARCHAR(20),
    checked_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX ix_health_check_name_checked ON monitoring.health_check_results (check_name, checked_at DESC);

-- Configurable thresholds
CREATE TABLE IF NOT EXISTS monitoring.alert_thresholds (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    metric_name VARCHAR(100) NOT NULL,
    warning_threshold DECIMAL NOT NULL,
    critical_threshold DECIMAL NOT NULL,
    evaluation_window_minutes INT NOT NULL DEFAULT 5,
    consecutive_breaches_for_incident INT NOT NULL DEFAULT 3,
    consecutive_breaches_current INT NOT NULL DEFAULT 0,
    is_enabled BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE UNIQUE INDEX uq_alert_thresholds_metric ON monitoring.alert_thresholds (metric_name);

-- Seed default thresholds
INSERT INTO monitoring.alert_thresholds
    (metric_name, warning_threshold, critical_threshold, evaluation_window_minutes, consecutive_breaches_for_incident)
VALUES
    ('db_connection_pool_pct',  70, 90, 5, 3),
    ('memory_usage_pct',        75, 90, 5, 3),
    ('disk_usage_pct',          80, 95, 15, 2),
    ('avg_api_response_ms',   2000, 5000, 5, 3),
    ('hangfire_queue_depth',   100, 500, 10, 3)
ON CONFLICT DO NOTHING;
```

---

## 9. Health Check Registration

```csharp
// In MonitoringInfrastructureExtensions.cs
services
    .AddHealthChecks()
    .AddNpgsql(
        connectionString,
        name: "database",
        tags: ["infrastructure", "database"])
    .AddHangfire(
        options => options.MinimumAvailableServers = 1,
        name: "hangfire_workers",
        tags: ["infrastructure", "workers"])
    .AddCheck<DiskSpaceHealthCheck>(
        "disk_space",
        tags: ["infrastructure", "disk"])
    .AddCheck<MemoryHealthCheck>(
        "memory",
        tags: ["infrastructure", "memory"]);

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("infrastructure")
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false   // liveness = process alive, no checks needed
});
```

---

## 10. Permission Constants

```csharp
// src/Modules/Monitoring/NGO.PMS.Monitoring.API/Permissions/MonitoringPermissions.cs
namespace NGO.PMS.Monitoring.API.Permissions;

public static class MonitoringPermissions
{
    public const string ViewIncidents     = "monitoring.incidents.view";
    public const string ManageIncidents   = "monitoring.incidents.manage";
    public const string ViewHealth        = "monitoring.health.view";
    public const string ManageThresholds  = "monitoring.thresholds.manage";
}
```

All permissions are assigned to the `SuperAdmin` role seed in PlatformAdmin module.

---

## 11. Important Notes

- **Stack traces**: The API layer must redact `StackTrace` from API responses unless the requesting user has a `monitoring.incidents.diagnostics` permission (a future refinement). For now, include stack traces in `IncidentDetailDto` only for SuperAdmin.
- **Retention**: A Hangfire daily job `PurgeOldSystemEventsJob` should delete `system_events` older than 30 days where `is_processed = true`. Add this in Stage 14.
- **No EF Core migrations**: This module uses DbUp like all others. Do not use `dotnet ef migrations add` — write SQL migration scripts.
- **MonitoringDbContext registration**: Register with `AddDbContext<MonitoringDbContext>` in the Monitoring module's extension method. It must NOT be wrapped by Finbuckle's `WithPerTenantAuthentication`.
