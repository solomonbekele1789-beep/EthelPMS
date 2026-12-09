using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform/audit-logs")]
[Authorize(Policy = "SuperAdmin")]
public class AuditLogsController(IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] Guid? tenantId = null,
        [FromQuery] string? schemaName = null,
        [FromQuery] string? tableName = null,
        [FromQuery] string? operation = null,
        [FromQuery] string? userEmail = null,
        [FromQuery] string? search = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var (where, parameters) = BuildFilter(tenantId, schemaName, tableName, operation, userEmail, search, from, to);

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var totalCount = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(1) FROM audit.audit_logs a {where}",
            parameters);

        parameters.Add("PageSize", pageSize);
        parameters.Add("Offset", (page - 1) * pageSize);

        var items = await conn.QueryAsync<AuditLogEntryRow>(
            $"""
            SELECT a.id AS Id,
                   a.schema_name AS SchemaName,
                   a.table_name AS TableName,
                   a.entity_id AS EntityId,
                   a.operation AS Operation,
                   a.changed_columns AS ChangedColumns,
                   a.old_values::text AS OldValues,
                   a.new_values::text AS NewValues,
                   a.user_id AS UserId,
                   a.user_email AS UserEmail,
                   a.organization_id AS OrganizationId,
                   t.name AS TenantName,
                   a.correlation_id AS CorrelationId,
                   a.ip_address AS IpAddress,
                   a.timestamp AS Timestamp
            FROM audit.audit_logs a
            LEFT JOIN platform.tenants t ON t.id = a.organization_id
            {where}
            ORDER BY a.timestamp DESC
            LIMIT @PageSize OFFSET @Offset
            """,
            parameters);

        return Ok(new { items, totalCount, page, pageSize });
    }

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] Guid? tenantId = null,
        [FromQuery] string? schemaName = null,
        [FromQuery] string? operation = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        CancellationToken ct = default)
    {
        var (where, parameters) = BuildFilter(tenantId, schemaName, null, operation, null, null, from, to);

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var items = await conn.QueryAsync<AuditLogEntryRow>(
            $"""
            SELECT a.id AS Id,
                   a.schema_name AS SchemaName,
                   a.table_name AS TableName,
                   a.entity_id AS EntityId,
                   a.operation AS Operation,
                   a.user_email AS UserEmail,
                   a.organization_id AS OrganizationId,
                   t.name AS TenantName,
                   a.ip_address AS IpAddress,
                   a.timestamp AS Timestamp
            FROM audit.audit_logs a
            LEFT JOIN platform.tenants t ON t.id = a.organization_id
            {where}
            ORDER BY a.timestamp DESC
            LIMIT 5000
            """,
            parameters);

        var sb = new StringBuilder();
        sb.AppendLine("Id,TimestampUtc,Tenant,Schema,Table,EntityId,Operation,UserEmail,IpAddress");
        foreach (var r in items)
        {
            sb.AppendLine(string.Join(",",
                r.Id,
                r.Timestamp.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                Csv(r.TenantName ?? r.OrganizationId?.ToString() ?? "Platform"),
                Csv(r.SchemaName),
                Csv(r.TableName),
                Csv(r.EntityId),
                Csv(r.Operation),
                Csv(r.UserEmail),
                Csv(r.IpAddress)));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"ethelpms-audit-logs-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static (string Where, DynamicParameters Parameters) BuildFilter(
        Guid? tenantId, string? schemaName, string? tableName, string? operation,
        string? userEmail, string? search, DateTimeOffset? from, DateTimeOffset? to)
    {
        var clauses = new List<string>();
        var p = new DynamicParameters();

        if (tenantId.HasValue) { clauses.Add("a.organization_id = @TenantId"); p.Add("TenantId", tenantId.Value); }
        if (!string.IsNullOrWhiteSpace(schemaName)) { clauses.Add("a.schema_name = @SchemaName"); p.Add("SchemaName", schemaName.Trim()); }
        if (!string.IsNullOrWhiteSpace(tableName)) { clauses.Add("a.table_name ILIKE @TableName"); p.Add("TableName", $"%{tableName.Trim()}%"); }
        if (!string.IsNullOrWhiteSpace(operation)) { clauses.Add("a.operation = @Operation"); p.Add("Operation", operation.Trim().ToUpperInvariant()); }
        if (!string.IsNullOrWhiteSpace(userEmail)) { clauses.Add("a.user_email ILIKE @UserEmail"); p.Add("UserEmail", $"%{userEmail.Trim()}%"); }
        if (!string.IsNullOrWhiteSpace(search))
        {
            clauses.Add("(a.entity_id ILIKE @Search OR a.table_name ILIKE @Search OR a.user_email ILIKE @Search)");
            p.Add("Search", $"%{search.Trim()}%");
        }
        if (from.HasValue) { clauses.Add("a.timestamp >= @From"); p.Add("From", from.Value); }
        if (to.HasValue) { clauses.Add("a.timestamp <= @To"); p.Add("To", to.Value); }

        var where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : string.Empty;
        return (where, p);
    }

    private static string Csv(string? val) =>
        $"\"{(val ?? string.Empty).Replace("\"", "\"\"")}\"";

    private sealed record AuditLogEntryRow(
        long Id, string SchemaName, string TableName, string EntityId, string Operation,
        string[]? ChangedColumns, string? OldValues, string? NewValues,
        Guid? UserId, string? UserEmail, Guid? OrganizationId, string? TenantName,
        string? CorrelationId, string? IpAddress, DateTimeOffset Timestamp);
}
