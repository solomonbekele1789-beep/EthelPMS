using Dapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using NGO.PMS.SharedKernel.Authorization;
using Npgsql;

namespace NGO.PMS.Identity.Infrastructure.Services;

/// <summary>
/// Dapper-based permission service for fast RBAC + ABAC authorization reads.
/// Results are cached per user for 5 minutes to avoid a DB hit on every request.
/// </summary>
public class PermissionService : IPermissionService
{
    private readonly string _connectionString;
    private readonly IMemoryCache _cache;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public PermissionService(IConfiguration config, IMemoryCache cache)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection not configured.");
        _cache = cache;
    }

    private static string PermissionCacheKey(Guid userId) => $"permissions:{userId}";
    private static string RolesCacheKey(Guid userId) => $"roles:{userId}";

    public async Task<IReadOnlyList<string>> GetUserPermissionsAsync(
        Guid userId, CancellationToken ct = default)
    {
        var cacheKey = PermissionCacheKey(userId);
        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<string>? cached) && cached is not null)
            return cached;

        await using var conn = new NpgsqlConnection(_connectionString);
        var sql = """
            SELECT DISTINCT p.code
            FROM identity.user_roles ur
            JOIN identity.role_permissions rp ON rp.role_id = ur.role_id
            JOIN identity.permissions p ON p.id = rp.permission_id
            WHERE ur.user_id = @UserId
            """;
        var result = await conn.QueryAsync<string>(sql, new { UserId = userId });
        var permissions = result.ToList().AsReadOnly();

        _cache.Set(cacheKey, permissions, CacheTtl);
        return permissions;
    }

    public async Task<bool> HasPermissionAsync(
        Guid userId, string permissionCode, CancellationToken ct = default)
    {
        // Reuse the cached permission list rather than issuing a separate DB query.
        var permissions = await GetUserPermissionsAsync(userId, ct);
        return permissions.Contains(permissionCode, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<string>> GetUserRolesAsync(
        Guid userId, CancellationToken ct = default)
    {
        var cacheKey = RolesCacheKey(userId);
        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<string>? cached) && cached is not null)
            return cached;

        await using var conn = new NpgsqlConnection(_connectionString);
        var sql = """
            SELECT r.name
            FROM identity.user_roles ur
            JOIN identity.roles r ON r.id = ur.role_id
            WHERE ur.user_id = @UserId
            """;
        var result = await conn.QueryAsync<string>(sql, new { UserId = userId });
        var roles = result.ToList().AsReadOnly();

        _cache.Set(cacheKey, roles, CacheTtl);
        return roles;
    }

    /// <summary>
    /// Explicitly removes the permission and role cache entries for the given user.
    /// Call when a user's roles or permissions are changed.
    /// </summary>
    public void InvalidateUserCache(Guid userId)
    {
        _cache.Remove(PermissionCacheKey(userId));
        _cache.Remove(RolesCacheKey(userId));
    }

    public async Task<bool> EvaluateAttributeRulesAsync(
        Guid userId, string permissionCode,
        Dictionary<string, object> context, CancellationToken ct = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        var userInfo = await conn.QueryFirstOrDefaultAsync<UserAttributeRow>(
            "SELECT id, organization_id, office_id FROM identity.users WHERE id = @UserId",
            new { UserId = userId });

        if (userInfo is null) return false;

        var sql = """
            SELECT ar.attribute_name, ar.operator, ar.attribute_value
            FROM identity.attribute_rules ar
            JOIN identity.permissions p ON p.id = ar.permission_id
            WHERE p.code = @Code AND ar.organization_id = @OrgId
            """;
        var rules = await conn.QueryAsync<AttributeRuleRow>(sql,
            new { Code = permissionCode, OrgId = userInfo.OrganizationId });

        foreach (var rule in rules)
        {
            var expected = ResolveDynamicValue(rule.AttributeValue, userInfo);
            if (!EvaluateRule(rule.AttributeName, rule.Operator, expected, context))
                return false;
        }
        return true;
    }

    internal static string ResolveDynamicValue(string rawValue, UserAttributeRow user) =>
        rawValue switch
        {
            "{{user.id}}" => user.Id.ToString(),
            "{{user.office_id}}" => user.OfficeId?.ToString() ?? string.Empty,
            "{{user.organization_id}}" => user.OrganizationId.ToString(),
            _ => rawValue
        };

    internal static bool EvaluateRule(
        string attributeName,
        string op,
        string expectedValue,
        Dictionary<string, object> context)
    {
        if (!context.TryGetValue(attributeName, out var value) || value is null) return false;
        var actual = value.ToString() ?? string.Empty;

        return op.ToLowerInvariant() switch
        {
            "eq" or "equals" => string.Equals(actual, expectedValue, StringComparison.OrdinalIgnoreCase),
            "neq" or "not_equals" => !string.Equals(actual, expectedValue, StringComparison.OrdinalIgnoreCase),
            "in" => expectedValue.Split(',', StringSplitOptions.TrimEntries)
                .Contains(actual, StringComparer.OrdinalIgnoreCase),
            "lt" or "less_than" => decimal.TryParse(actual, out var a1) && decimal.TryParse(expectedValue, out var e1) && a1 < e1,
            "lte" or "less_than_or_equal" => decimal.TryParse(actual, out var a2) && decimal.TryParse(expectedValue, out var e2) && a2 <= e2,
            "gt" or "greater_than" => decimal.TryParse(actual, out var a3) && decimal.TryParse(expectedValue, out var e3) && a3 > e3,
            "gte" or "greater_than_or_equal" => decimal.TryParse(actual, out var a4) && decimal.TryParse(expectedValue, out var e4) && a4 >= e4,
            _ => false
        };
    }

    internal record UserAttributeRow(Guid Id, Guid OrganizationId, Guid? OfficeId);
    private record AttributeRuleRow(string AttributeName, string Operator, string AttributeValue);
}
