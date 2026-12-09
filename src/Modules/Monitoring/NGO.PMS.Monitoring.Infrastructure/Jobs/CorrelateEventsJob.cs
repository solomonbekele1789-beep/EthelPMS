using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.Monitoring;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Entities;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.Monitoring.Infrastructure.Persistence;

namespace NGO.PMS.Monitoring.Infrastructure.Jobs;

public class CorrelateEventsJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CorrelateEventsJob> _logger;
    private const int BatchSize = 500;

    public CorrelateEventsJob(
        IServiceScopeFactory scopeFactory,
        ILogger<CorrelateEventsJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
            var scopeClassifier = scope.ServiceProvider.GetRequiredService<IScopeClassifier>();
            var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
            var superAdminProvider = scope.ServiceProvider.GetRequiredService<ISuperAdminRecipientProvider>();

            var unprocessed = await db.SystemEvents
                .Where(e => !e.IsProcessed)
                .OrderBy(e => e.OccurredAt)
                .Take(BatchSize)
                .ToListAsync(ct);

            if (unprocessed.Count == 0) return;

            var grouped = unprocessed.GroupBy(e => e.Fingerprint);

            foreach (var group in grouped)
            {
                var events = group.ToList();
                var representative = events.OrderByDescending(e => e.OccurredAt).First();

                var distinctTenants = events
                    .Where(e => e.TenantId.HasValue)
                    .Select(e => e.TenantId!.Value)
                    .Distinct()
                    .ToList();

                var incidentScope = await scopeClassifier.ClassifyAsync(distinctTenants.Count, ct);

                var existingIncident = await db.Incidents
                    .FirstOrDefaultAsync(i =>
                        i.Fingerprint == group.Key &&
                        i.Status != IncidentStatus.Resolved, ct)
                    ?? await db.Incidents
                        .Where(i => i.Fingerprint == group.Key && i.Status == IncidentStatus.Resolved)
                        .OrderByDescending(i => i.LastOccurrenceAt)
                        .FirstOrDefaultAsync(ct);

                if (existingIncident is null)
                {
                    var repDto = MapToDto(representative);
                    var severity = SeverityClassifier.Classify(repDto);
                    var (emergency, permanent) = RecommendationEngine.GetRecommendations(repDto);

                    existingIncident = Incident.Create(
                        title: BuildTitle(representative),
                        scope: incidentScope,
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
                        organizationId: incidentScope == IncidentScope.TenantSpecific
                            ? representative.TenantId : null
                    );

                    db.Incidents.Add(existingIncident);
                    await db.SaveChangesAsync(ct);

                    foreach (var evt in events)
                        existingIncident.RecordOccurrence(evt, distinctTenants.Count);

                    await PublishIncidentCreatedNotificationsAsync(
                        existingIncident, publisher, superAdminProvider, ct);
                }
                else
                {
                    foreach (var evt in events)
                        existingIncident.RecordOccurrence(evt, distinctTenants.Count);
                }

                foreach (var evt in events)
                    evt.MarkProcessed();
            }

            await db.SaveChangesAsync(ct);
            _logger.LogDebug("Correlated {Count} system events into incidents", unprocessed.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in CorrelateEventsJob");
        }
    }

    private static string BuildTitle(SystemEvent evt)
    {
        if (!string.IsNullOrEmpty(evt.ExceptionType))
            return $"{evt.ExceptionType.Split('.').Last()} in {evt.Module}";

        if (evt.HttpStatusCode.HasValue)
            return $"HTTP {evt.HttpStatusCode} on {evt.Endpoint ?? evt.Module}";

        return $"{evt.EventCategory} in {evt.Module}";
    }

    private static SystemEventDto MapToDto(SystemEvent evt) => new()
    {
        TenantId = evt.TenantId,
        Fingerprint = evt.Fingerprint,
        EventCategory = evt.EventCategory,
        Severity = evt.Severity,
        TraceId = evt.TraceId,
        SpanId = evt.SpanId,
        Module = evt.Module,
        Endpoint = evt.Endpoint,
        HttpStatusCode = evt.HttpStatusCode,
        ExceptionType = evt.ExceptionType,
        ErrorCode = evt.ErrorCode,
        ErrorMessage = evt.ErrorMessage,
        OccurredAt = evt.OccurredAt
    };

    private static async Task PublishIncidentCreatedNotificationsAsync(
        Incident incident,
        IPublisher publisher,
        ISuperAdminRecipientProvider superAdminProvider,
        CancellationToken ct)
    {
        var recipients = await superAdminProvider.GetSuperAdminUserIdsAsync(ct);
        if (recipients.Count == 0) return;

        var orgId = incident.OrganizationId ?? Guid.Empty;

        if (incident.Severity == IncidentSeverity.Critical || incident.Scope == IncidentScope.Platform)
        {
            await publisher.Publish(new CriticalIncidentDetectedIntegrationEvent
            {
                OrganizationId = orgId,
                IncidentId = incident.Id,
                IncidentNumber = incident.IncidentNumber,
                Title = incident.Title,
                Severity = incident.Severity.ToString(),
                Scope = incident.Scope.ToString(),
                AffectedTenantCount = incident.AffectedTenantCount,
                RecipientUserIds = recipients
            }, ct);
        }
        else
        {
            await publisher.Publish(new IncidentCreatedIntegrationEvent
            {
                OrganizationId = orgId,
                IncidentId = incident.Id,
                IncidentNumber = incident.IncidentNumber,
                Title = incident.Title,
                Severity = incident.Severity.ToString(),
                Scope = incident.Scope.ToString(),
                AffectedTenantCount = incident.AffectedTenantCount,
                RecipientUserIds = recipients
            }, ct);
        }
    }
}
