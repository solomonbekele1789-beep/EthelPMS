using System.Text.Json;

namespace NGO.PMS.ImportExport.Infrastructure.Services;

/// <summary>
/// Maps flattened KoboToolbox submission fields into normalized target entity fields.
/// Supports:
/// 1) {"kobo_field": "targetField"}
/// 2) {"fields": {"kobo_field": "targetField"}, "defaults": {"projectId": "..."}}
/// 3) [{"source": "kobo_field", "target": "targetField"}]
/// </summary>
public static class KoboMappingHelper
{
    public static Dictionary<string, string?> MapSubmission(
        string mappingConfigJson,
        IReadOnlyDictionary<string, string?> rawFields)
    {
        var mapped = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var (fieldMap, defaults) = ParseMapping(mappingConfigJson);

        foreach (var (key, value) in defaults)
        {
            mapped[key] = value;
        }

        foreach (var (sourceKey, targetKey) in fieldMap)
        {
            if (string.IsNullOrWhiteSpace(targetKey))
                continue;

            if (TryResolveRawValue(rawFields, sourceKey, out var value))
            {
                mapped[targetKey.Trim()] = value;
            }
        }

        return mapped;
    }

    private static bool TryResolveRawValue(
        IReadOnlyDictionary<string, string?> rawFields,
        string sourceKey,
        out string? value)
    {
        if (rawFields.TryGetValue(sourceKey, out value))
            return true;

        // Also match leaf question name if Kobo stored a group prefix (e.g. group_demo/first_name)
        var suffix = "/" + sourceKey.Trim();
        foreach (var kvp in rawFields)
        {
            if (kvp.Key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                value = kvp.Value;
                return true;
            }
        }

        value = null;
        return false;
    }

    private static (Dictionary<string, string> Fields, Dictionary<string, string?> Defaults) ParseMapping(string json)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var defaults = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(json))
            return (fields, defaults);

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in root.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object &&
                        item.TryGetProperty("source", out var src) &&
                        item.TryGetProperty("target", out var tgt) &&
                        src.ValueKind == JsonValueKind.String &&
                        tgt.ValueKind == JsonValueKind.String)
                    {
                        fields[src.GetString()!] = tgt.GetString()!;
                    }
                }
                return (fields, defaults);
            }

            if (root.ValueKind != JsonValueKind.Object)
                return (fields, defaults);

            if (root.TryGetProperty("fields", out var fieldsObj) && fieldsObj.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in fieldsObj.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.String)
                        fields[prop.Name] = prop.Value.GetString()!;
                }

                if (root.TryGetProperty("defaults", out var defObj) && defObj.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in defObj.EnumerateObject())
                    {
                        defaults[prop.Name] = prop.Value.ValueKind == JsonValueKind.Null ? null : prop.Value.ToString();
                    }
                }
                return (fields, defaults);
            }

            foreach (var prop in root.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.String)
                    fields[prop.Name] = prop.Value.GetString()!;
            }
        }
        catch (JsonException)
        {
            // Invalid JSON mapping yields empty dictionary; caller reports meaningful errors
        }

        return (fields, defaults);
    }
}
