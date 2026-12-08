using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Application.Services;

public static class RecommendationEngine
{
    public static (string? Emergency, string? Permanent) GetRecommendations(SystemEventDto evt)
    {
        var shortException = evt.ExceptionType?.Split('.').Last();

        return (shortException, evt.EventCategory, evt.Module) switch
        {
            ("DbUpdateConcurrencyException", _, _) => (
                "Reload the record and retry the operation. No data was lost.",
                "Review optimistic concurrency configuration (xmin) and consider retry policies in handlers."),

            ("DbUpdateException", _, _) => (
                "Check database connectivity and constraint violations. Review recent migrations.",
                "Add database constraints and validate inputs before EF Core save operations."),

            ("NpgsqlException" or "PostgresException", _, _) => (
                "Verify database connection pool availability and restart connection pooling if exhausted.",
                "Review DbContext lifetime, connection pool limits, and query efficiency."),

            ("UnauthorizedAccessException", _, _) => (
                "Verify user permissions and role assignments in the system.",
                "Review RBAC permission grant logic and ensure role seed data is correct."),

            (_, SystemEventCategory.SlowQuery, _) => (
                "Check for missing database indexes or parameter sniffing issues.",
                "Add query plan analysis to your review process. Consider Dapper for read-heavy queries."),

            (_, SystemEventCategory.HealthDegradation, _) => (
                "Check system resources (CPU, memory, disk) and restart affected services if necessary.",
                "Review resource scaling, add monitoring alerts, and investigate root cause of degradation."),

            (_, _, "FundAccounting" or "CashBank") => (
                "Halt financial operations for affected tenant until the issue is resolved to prevent data inconsistency.",
                "Review financial transaction atomicity, double-check journal entry balancing logic."),

            (_, SystemEventCategory.ThresholdBreach, _) => (
                "Monitor the metric closely. Consider scaling resources or reducing load.",
                "Investigate the root cause of the threshold breach and adjust infrastructure capacity."),

            _ => (
                "Review application logs for more context. Check if the issue is tenant-specific or platform-wide.",
                "Identify and fix the root cause. Add additional validation or error handling if appropriate.")
        };
    }
}
