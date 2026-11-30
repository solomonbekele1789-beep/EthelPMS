using System.Text;
using System.Text.Json;
using NGO.PMS.ImportExport.Domain.Abstractions;

namespace NGO.PMS.ImportExport.Infrastructure.Services;

/// <summary>
/// CSV-based export processor. Generates CSV files for data export.
/// The export pipeline:
///   1. The ExportJob handler queries the module's read-side via the IDataExportProvider (per module).
///   2. The raw rows are serialised to JSON and stored in the ExportJob entity.
///   3. This processor converts those rows into well-formed CSV bytes and returns them as a stream.
///
/// For Excel (.xlsx) or PDF, integrate ClosedXML or QuestPDF and register
/// additional IExportProcessor implementations alongside this one.
/// </summary>
public sealed class CsvExportProcessor : IExportProcessor
{
    public Task<Stream> ExportAsync(
        string module, string entityType, string format, string? filterCriteria, CancellationToken ct = default)
    {
        // filterCriteria is a JSON object: { "columns": ["col1","col2",...], "rows": [[v1,v2,...],[...]] }
        // This format is set by the application-layer export handler before calling this processor.

        var sb = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(filterCriteria))
        {
            try
            {
                using var doc = JsonDocument.Parse(filterCriteria);
                var root = doc.RootElement;

                // Write header row
                if (root.TryGetProperty("columns", out var cols) && cols.ValueKind == JsonValueKind.Array)
                {
                    sb.AppendLine(string.Join(",", cols.EnumerateArray()
                        .Select(c => EscapeCsvField(c.GetString() ?? string.Empty))));
                }

                // Write data rows
                if (root.TryGetProperty("rows", out var rows) && rows.ValueKind == JsonValueKind.Array)
                {
                    foreach (var row in rows.EnumerateArray())
                    {
                        if (row.ValueKind != JsonValueKind.Array) continue;

                        sb.AppendLine(string.Join(",", row.EnumerateArray()
                            .Select(v => EscapeCsvField(v.ValueKind == JsonValueKind.String
                                ? (v.GetString() ?? string.Empty)
                                : v.GetRawText()))));
                    }
                }

                // If no rows/columns keys, fall through to metadata stub
                if (root.TryGetProperty("columns", out _))
                {
                    Stream csvStream = new MemoryStream(Encoding.UTF8.GetBytes(sb.ToString()));
                    return Task.FromResult(csvStream);
                }
            }
            catch
            {
                // Malformed filterCriteria — emit metadata stub below
            }
        }

        // Fallback: metadata-only stub row so callers always get a valid CSV
        sb.Clear();
        sb.AppendLine("module,entityType,format,exported_at,note");
        sb.AppendLine($"{EscapeCsvField(module)},{EscapeCsvField(entityType)},{EscapeCsvField(format)}," +
                      $"{EscapeCsvField(DateTimeOffset.UtcNow.ToString("O"))}," +
                      "\"No data rows available. Configure the module export handler to supply row data.\"");

        Stream fallbackStream = new MemoryStream(Encoding.UTF8.GetBytes(sb.ToString()));
        return Task.FromResult(fallbackStream);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static string EscapeCsvField(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
