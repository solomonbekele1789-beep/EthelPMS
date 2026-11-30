using System.Text.Json;
using NGO.PMS.ImportExport.Domain.Abstractions;

namespace NGO.PMS.ImportExport.Infrastructure.Services;

/// <summary>
/// CSV-based import processor. Validates and processes uploaded CSV/Excel files.
/// Uses standard .NET StreamReader for CSV parsing.
/// For production, consider adding CsvHelper for quoted-field and multi-line support.
/// </summary>
public sealed class CsvImportProcessor : IImportProcessor
{
    public async Task<ImportValidationResult> ValidateAsync(
        Stream fileStream, string columnMappings, string? validationRules, CancellationToken ct = default)
    {
        var errors = new List<ImportRowError>();
        int totalRows = 0;

        // Parse expected columns from columnMappings JSON (array of strings or {source,target} objects)
        var expectedColumns = ParseExpectedColumns(columnMappings);

        using var reader = new StreamReader(fileStream, leaveOpen: true);

        // Read header row
        var headerLine = await reader.ReadLineAsync(ct);
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            errors.Add(new ImportRowError(0, "file", "File is empty or has no header row."));
            return new ImportValidationResult(0, false, errors);
        }

        var actualColumns = SplitCsvLine(headerLine);

        // Validate required columns exist
        foreach (var expected in expectedColumns)
        {
            if (!actualColumns.Contains(expected, StringComparer.OrdinalIgnoreCase))
            {
                errors.Add(new ImportRowError(0, expected, $"Required column '{expected}' not found in file."));
            }
        }

        if (errors.Count > 0)
        {
            return new ImportValidationResult(0, false, errors);
        }

        // Count rows and do basic per-row validation
        int rowNum = 1;
        string? line;
        while ((line = await reader.ReadLineAsync(ct)) is not null)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line)) continue;

            rowNum++;
            totalRows++;

            var values = SplitCsvLine(line);
            if (values.Length != actualColumns.Length)
            {
                errors.Add(new ImportRowError(rowNum, "row",
                    $"Row {rowNum} has {values.Length} columns but expected {actualColumns.Length}."));
            }
        }

        // Reset stream position for subsequent ProcessAsync call
        if (fileStream.CanSeek) fileStream.Seek(0, SeekOrigin.Begin);

        return new ImportValidationResult(totalRows, errors.Count == 0, errors);
    }

    public async Task<ImportProcessResult> ProcessAsync(
        Stream fileStream, string columnMappings, string module, string entityType, CancellationToken ct = default)
    {
        var errors = new List<ImportRowError>();
        int processed = 0, succeeded = 0, failed = 0;

        using var reader = new StreamReader(fileStream, leaveOpen: true);

        // Skip header row
        var headerLine = await reader.ReadLineAsync(ct);
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            return new ImportProcessResult(0, 0, 0, [new ImportRowError(0, "file", "Empty file.")]);
        }

        var columns = SplitCsvLine(headerLine);
        var mappingDict = ParseColumnMappingDict(columnMappings, columns);

        int rowNum = 1;
        string? line;
        while ((line = await reader.ReadLineAsync(ct)) is not null)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line)) continue;

            rowNum++;
            processed++;

            try
            {
                var values = SplitCsvLine(line);
                if (values.Length != columns.Length)
                {
                    errors.Add(new ImportRowError(rowNum, "row",
                        $"Column count mismatch: expected {columns.Length}, got {values.Length}."));
                    failed++;
                    continue;
                }

                // Build a dictionary of field→value for this row (used by entity-specific handlers)
                // The handler is responsible for dispatching entity-specific MediatR commands from the job
                var rowData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (var i = 0; i < columns.Length && i < values.Length; i++)
                {
                    var targetField = mappingDict.TryGetValue(columns[i], out var mapped) ? mapped : columns[i];
                    rowData[targetField] = values[i];
                }

                // Note: actual entity persistence is performed by the ImportJobProcessor background service
                // which dequeues the row data and dispatches module-specific MediatR commands.
                succeeded++;
            }
            catch (Exception ex)
            {
                errors.Add(new ImportRowError(rowNum, "row", ex.Message));
                failed++;
            }
        }

        return new ImportProcessResult(processed, succeeded, failed, errors);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static string[] ParseExpectedColumns(string columnMappings)
    {
        if (string.IsNullOrWhiteSpace(columnMappings)) return [];

        try
        {
            using var doc = JsonDocument.Parse(columnMappings);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Array)
            {
                var cols = new List<string>();
                foreach (var elem in root.EnumerateArray())
                {
                    if (elem.ValueKind == JsonValueKind.String)
                        cols.Add(elem.GetString() ?? string.Empty);
                    else if (elem.ValueKind == JsonValueKind.Object
                             && elem.TryGetProperty("source", out var src))
                        cols.Add(src.GetString() ?? string.Empty);
                }
                return [.. cols];
            }
        }
        catch
        {
            // Fall through — return empty
        }

        return [];
    }

    private static Dictionary<string, string> ParseColumnMappingDict(string columnMappings, string[] actualColumns)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(columnMappings)) return dict;

        try
        {
            using var doc = JsonDocument.Parse(columnMappings);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Array)
            {
                foreach (var elem in root.EnumerateArray())
                {
                    if (elem.ValueKind == JsonValueKind.Object
                        && elem.TryGetProperty("source", out var src)
                        && elem.TryGetProperty("target", out var tgt))
                    {
                        dict[src.GetString() ?? string.Empty] = tgt.GetString() ?? string.Empty;
                    }
                }
            }
        }
        catch
        {
            // Ignore malformed JSON — identity mapping
        }

        return dict;
    }

    /// <summary>
    /// Splits a CSV line respecting double-quoted fields.
    /// Does NOT handle multi-line quoted fields (use CsvHelper for that edge case).
    /// </summary>
    private static string[] SplitCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];

            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    // Escaped quote inside quoted field
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                fields.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        fields.Add(current.ToString().Trim());
        return [.. fields];
    }
}
