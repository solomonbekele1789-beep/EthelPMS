using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using NGO.PMS.ImportExport.Application.Abstractions;

namespace NGO.PMS.ImportExport.Infrastructure.Services;

public sealed partial class KoboToolboxClient : IKoboToolboxClient
{
    private static readonly Regex AssetPathRegex = GenerateAssetPathRegex();
    private readonly HttpClient _http;
    private readonly ILogger<KoboToolboxClient> _logger;

    public KoboToolboxClient(HttpClient http, ILogger<KoboToolboxClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<KoboConnectionTestResult> TestConnectionAsync(
        string sourceUrl,
        string? apiKey,
        string? formId,
        CancellationToken ct = default)
    {
        if (!TryResolveEndpoint(sourceUrl, formId, out var baseUri, out var resolvedFormId, out var resolveError))
        {
            return new KoboConnectionTestResult(false, formId ?? string.Empty, null, 0, resolveError, []);
        }

        var url = $"{baseUri}/api/v2/assets/{Uri.EscapeDataString(resolvedFormId)}/?format=json";
        using var req = BuildRequest(HttpMethod.Get, url, apiKey);

        try
        {
            using var resp = await _http.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);

            if (!resp.IsSuccessStatusCode)
            {
                return new KoboConnectionTestResult(
                    false,
                    resolvedFormId,
                    null,
                    0,
                    $"KoboToolbox returned HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase}).",
                    []);
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var assetName = root.TryGetProperty("name", out var n) ? n.GetString() : null;
            var subCount = root.TryGetProperty("deployment__submission_count", out var sc) && sc.TryGetInt32(out var countVal)
                ? countVal
                : 0;

            var fields = ExtractSurveyFields(root);
            return new KoboConnectionTestResult(true, resolvedFormId, assetName, subCount, null, fields);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Failed to connect to KoboToolbox asset {FormId} at {BaseUri}", resolvedFormId, baseUri);
            return new KoboConnectionTestResult(false, resolvedFormId, null, 0, ex.Message, []);
        }
    }

    public async Task<KoboFetchResult> FetchSubmissionsAsync(
        string sourceUrl,
        string? apiKey,
        string? formId,
        long? afterSubmissionId = null,
        int limit = 200,
        CancellationToken ct = default)
    {
        if (!TryResolveEndpoint(sourceUrl, formId, out var baseUri, out var resolvedFormId, out var resolveError))
        {
            return new KoboFetchResult(false, resolveError, []);
        }

        var clampedLimit = Math.Clamp(limit, 1, 1000);
        var url = $"{baseUri}/api/v2/assets/{Uri.EscapeDataString(resolvedFormId)}/data/?format=json&sort=%7B%22_id%22%3A1%7D&limit={clampedLimit}";
        if (afterSubmissionId.HasValue)
        {
            var queryJson = Uri.EscapeDataString($"{{\"_id\":{{\"$gt\":{afterSubmissionId.Value}}}}}");
            url += $"&query={queryJson}";
        }

        using var req = BuildRequest(HttpMethod.Get, url, apiKey);

        try
        {
            using var resp = await _http.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);

            if (!resp.IsSuccessStatusCode)
            {
                return new KoboFetchResult(
                    false,
                    $"KoboToolbox returned HTTP {(int)resp.StatusCode} ({resp.ReasonPhrase}).",
                    []);
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var results = new List<KoboSubmissionRecord>();

            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("results", out var resultsElem) && resultsElem.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in resultsElem.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                        results.Add(ParseSubmissionElement(item));
                }
            }
            else if (root.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in root.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object)
                        results.Add(ParseSubmissionElement(item));
                }
            }

            return new KoboFetchResult(true, null, results);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Failed to fetch KoboToolbox submissions for {FormId}", resolvedFormId);
            return new KoboFetchResult(false, ex.Message, []);
        }
    }

    public static KoboSubmissionRecord ParseSubmissionElement(JsonElement obj)
    {
        var fields = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        FlattenJsonObject(obj, prefix: null, fields);

        long? numericId = null;
        string externalId = Guid.NewGuid().ToString("N");
        if (fields.TryGetValue("_id", out var idRaw) && !string.IsNullOrWhiteSpace(idRaw))
        {
            externalId = idRaw.Trim();
            if (long.TryParse(externalId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedId))
                numericId = parsedId;
        }
        else if (fields.TryGetValue("_uuid", out var uuidRaw) && !string.IsNullOrWhiteSpace(uuidRaw))
        {
            externalId = uuidRaw.Trim();
        }

        DateTimeOffset? submissionTime = null;
        if (fields.TryGetValue("_submission_time", out var timeRaw) &&
            DateTimeOffset.TryParse(timeRaw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedTime))
        {
            submissionTime = parsedTime;
        }

        return new KoboSubmissionRecord(numericId, externalId, submissionTime, fields);
    }

    internal static bool TryResolveEndpoint(
        string sourceUrl,
        string? formId,
        out string baseUri,
        out string resolvedFormId,
        out string? error)
    {
        baseUri = string.Empty;
        resolvedFormId = formId?.Trim() ?? string.Empty;
        error = null;

        if (string.IsNullOrWhiteSpace(sourceUrl) || !Uri.TryCreate(sourceUrl.Trim(), UriKind.Absolute, out var uri))
        {
            error = "Source URL must be a valid absolute URL (e.g. https://kf.kobotoolbox.org).";
            return false;
        }

        var path = uri.AbsolutePath.TrimEnd('/');
        var assetMatch = AssetPathRegex.Match(path);
        if (assetMatch.Success)
        {
            if (string.IsNullOrWhiteSpace(resolvedFormId))
                resolvedFormId = assetMatch.Groups["id"].Value;

            var prefix = path[..assetMatch.Index].TrimEnd('/');
            baseUri = $"{uri.Scheme}://{uri.Authority}{prefix}";
        }
        else
        {
            // Strip trailing /api/v2 if pasted
            if (path.EndsWith("/api/v2", StringComparison.OrdinalIgnoreCase))
                path = path[..^"/api/v2".Length];
            baseUri = $"{uri.Scheme}://{uri.Authority}{path}".TrimEnd('/');
        }

        if (string.IsNullOrWhiteSpace(resolvedFormId))
        {
            error = "Form ID (KoboToolbox asset UID) is required either in the Form ID field or inside the Source URL.";
            return false;
        }

        return true;
    }

    private static HttpRequestMessage BuildRequest(HttpMethod method, string url, string? apiKey)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var trimmed = apiKey.Trim();
            if (trimmed.StartsWith("Token ", StringComparison.OrdinalIgnoreCase))
                trimmed = trimmed["Token ".Length..].Trim();
            req.Headers.Authorization = new AuthenticationHeaderValue("Token", trimmed);
        }
        return req;
    }

    private static List<KoboFieldInfo> ExtractSurveyFields(JsonElement assetRoot)
    {
        var list = new List<KoboFieldInfo>();
        if (!assetRoot.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("survey", out var survey) ||
            survey.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        foreach (var q in survey.EnumerateArray())
        {
            var type = q.TryGetProperty("type", out var t) ? t.GetString() ?? string.Empty : string.Empty;
            if (type is "begin_group" or "end_group" or "begin_repeat" or "end_repeat" or "note")
                continue;

            var name = q.TryGetProperty("$xpath", out var xp) && !string.IsNullOrWhiteSpace(xp.GetString())
                ? xp.GetString()!
                : (q.TryGetProperty("name", out var nm) ? nm.GetString() ?? string.Empty : string.Empty);

            if (string.IsNullOrWhiteSpace(name))
                continue;

            string? label = null;
            if (q.TryGetProperty("label", out var lbl))
            {
                if (lbl.ValueKind == JsonValueKind.Array && lbl.GetArrayLength() > 0)
                    label = lbl[0].GetString();
                else if (lbl.ValueKind == JsonValueKind.String)
                    label = lbl.GetString();
            }

            list.Add(new KoboFieldInfo(name, type, label));
        }

        return list;
    }

    private static void FlattenJsonObject(JsonElement element, string? prefix, Dictionary<string, string?> target)
    {
        foreach (var prop in element.EnumerateObject())
        {
            var key = string.IsNullOrEmpty(prefix) ? prop.Name : $"{prefix}/{prop.Name}";
            switch (prop.Value.ValueKind)
            {
                case JsonValueKind.Object:
                    FlattenJsonObject(prop.Value, key, target);
                    break;
                case JsonValueKind.Array:
                    target[key] = prop.Value.GetRawText();
                    break;
                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                    target[key] = null;
                    break;
                case JsonValueKind.String:
                    target[key] = prop.Value.GetString();
                    break;
                default:
                    target[key] = prop.Value.ToString();
                    break;
            }
        }
    }

    [GeneratedRegex(@"/api/v2/assets/(?<id>[^/]+)", RegexOptions.IgnoreCase)]
    private static partial Regex GenerateAssetPathRegex();
}
