using FluentAssertions;
using NGO.PMS.Monitoring.Domain.Entities;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.Monitoring.Domain.Events;
using Xunit;

namespace NGO.PMS.Monitoring.Tests;

public sealed class IncidentLifecycleTests
{
    [Fact]
    public void Lifecycle_CreateAcknowledgeInvestigateResolveAndReopenOnNewOccurrence()
    {
        var tenantId = Guid.NewGuid();
        var incident = Incident.Create(
            title: "InvalidOperationException in Projects",
            scope: IncidentScope.TenantSpecific,
            severity: IncidentSeverity.High,
            category: "Exception",
            fingerprint: "abc123",
            module: "Projects",
            endpoint: "/api/v1/projects",
            exceptionType: "System.InvalidOperationException",
            errorCode: "500",
            description: "Test error",
            rootCause: null,
            emergencyFix: "Retry",
            permanentFix: "Fix bug",
            firstOccurrence: DateTimeOffset.UtcNow,
            organizationId: tenantId);

        incident.Status.Should().Be(IncidentStatus.New);
        incident.DomainEvents.Should().ContainSingle(e => e is IncidentCreatedDomainEvent);

        incident.Acknowledge();
        incident.Status.Should().Be(IncidentStatus.Acknowledged);
        incident.AcknowledgedAt.Should().NotBeNull();

        incident.StartInvestigation();
        incident.Status.Should().Be(IncidentStatus.Investigating);

        incident.AddNote("Checked logs", "SuperAdmin");
        incident.Notes.Should().HaveCount(1);

        incident.Resolve();
        incident.Status.Should().Be(IncidentStatus.Resolved);
        incident.ResolvedAt.Should().NotBeNull();
        incident.DomainEvents.Should().Contain(e => e is IncidentResolvedDomainEvent);

        var act = () => incident.Acknowledge();
        act.Should().Throw<InvalidOperationException>();

        // Scenario 5: same fingerprint fires again → reopens resolved incident
        var evt = SystemEvent.Create(
            tenantId: tenantId,
            fingerprint: "abc123",
            category: SystemEventCategory.Exception,
            severity: IncidentSeverity.High,
            traceId: "trace-1",
            spanId: "span-1",
            correlationId: null,
            module: "Projects",
            endpoint: "/api/v1/projects",
            httpStatusCode: 500,
            exceptionType: "System.InvalidOperationException",
            errorCode: "500",
            errorMessage: "Recurring error",
            stackTrace: null,
            occurredAt: DateTimeOffset.UtcNow);

        incident.RecordOccurrence(evt, distinctTenantCount: 1);

        incident.Status.Should().Be(IncidentStatus.Reopened);
        incident.ResolvedAt.Should().BeNull();
        incident.OccurrenceCount.Should().Be(2);
    }

    [Fact]
    public void Create_CriticalOrPlatformIncident_RaisesCriticalDomainEvent()
    {
        var incident = Incident.Create(
            title: "DB Down",
            scope: IncidentScope.Platform,
            severity: IncidentSeverity.Critical,
            category: "HealthDegradation",
            fingerprint: "db-down",
            module: "Infrastructure",
            endpoint: "postgresql",
            exceptionType: null,
            errorCode: null,
            description: "Database unreachable",
            rootCause: null,
            emergencyFix: null,
            permanentFix: null,
            firstOccurrence: DateTimeOffset.UtcNow,
            organizationId: null);

        incident.DomainEvents.Should().Contain(e => e is CriticalIncidentDetectedDomainEvent);
    }
}
