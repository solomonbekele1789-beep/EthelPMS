using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Application.Services;

public static class SeverityClassifier
{
    private static readonly Dictionary<string, IncidentSeverity> ExceptionRules =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["OutOfMemoryException"]        = IncidentSeverity.Critical,
            ["StackOverflowException"]      = IncidentSeverity.Critical,
            ["AccessViolationException"]    = IncidentSeverity.Critical,
            ["DbUpdateException"]           = IncidentSeverity.High,
            ["PostgresException"]           = IncidentSeverity.High,
            ["NpgsqlException"]             = IncidentSeverity.High,
            ["TimeoutException"]            = IncidentSeverity.High,
            ["HttpRequestException"]        = IncidentSeverity.Medium,
            ["UnauthorizedAccessException"] = IncidentSeverity.Medium,
            ["DbUpdateConcurrencyException"]= IncidentSeverity.Low,
            ["NotFoundException"]           = IncidentSeverity.Low,
            ["ValidationException"]         = IncidentSeverity.Low,
            ["BusinessRuleException"]       = IncidentSeverity.Low,
        };

    public static IncidentSeverity Classify(SystemEventDto evt)
    {
        if (evt.EventCategory == SystemEventCategory.HealthDegradation)
            return IncidentSeverity.High;

        if (evt.EventCategory == SystemEventCategory.SlowQuery)
            return IncidentSeverity.Low;

        if (evt.EventCategory == SystemEventCategory.ThresholdBreach)
            return IncidentSeverity.Medium;

        if (evt.HttpStatusCode.HasValue)
        {
            if (evt.HttpStatusCode >= 500) return IncidentSeverity.High;
            if (evt.HttpStatusCode >= 400) return IncidentSeverity.Low;
        }

        if (!string.IsNullOrEmpty(evt.ExceptionType))
        {
            var shortName = evt.ExceptionType.Split('.').Last();
            if (ExceptionRules.TryGetValue(shortName, out var severity))
            {
                // Financial modules escalate Medium → High
                if (severity == IncidentSeverity.Medium &&
                    evt.Module is "FundAccounting" or "CashBank" or "Procurement" or "Donors")
                    return IncidentSeverity.High;

                return severity;
            }
        }

        return IncidentSeverity.Medium;
    }
}
