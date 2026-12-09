namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

public static class MonitoringNotificationTemplates
{
    public const string IncidentCreated = "monitoring.incident.created";
    public const string IncidentCritical = "monitoring.incident.critical";
    public const string IncidentResolved = "monitoring.incident.resolved";

    public const string IncidentCreatedTitleTemplate = "New {severity} incident: {title}";
    public const string IncidentCriticalTitleTemplate = "CRITICAL: {title} — {affectedTenantCount} tenant(s) affected";
    public const string IncidentResolvedTitleTemplate = "Incident {incidentNumber} resolved";
}
