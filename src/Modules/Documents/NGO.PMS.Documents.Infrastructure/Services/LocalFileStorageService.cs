using NGO.PMS.Documents.Application.Abstractions;

namespace NGO.PMS.Documents.Infrastructure.Services;

/// <summary>
/// Local filesystem-based file storage implementation.
/// In production, replace with Supabase Storage, Azure Blob, or S3.
/// </summary>
public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;

    public LocalFileStorageService()
    {
        _basePath = Path.Combine(AppContext.BaseDirectory, "storage", "documents");
        Directory.CreateDirectory(_basePath);
    }

    public async Task<string> UploadAsync(Stream stream, string fileName, string contentType, CancellationToken ct)
    {
        // Strip directory components to prevent path traversal via caller-supplied filename
        var safeName = Path.GetFileName(fileName);
        var uniqueName = $"{Guid.NewGuid():N}_{safeName}";
        var filePath = Path.GetFullPath(Path.Combine(_basePath, uniqueName));
        EnsureWithinBase(filePath);
        await using var fileStream = File.Create(filePath);
        await stream.CopyToAsync(fileStream, ct);
        return $"local://{uniqueName}";
    }

    public Task<Stream> DownloadAsync(string storageUrl, CancellationToken ct)
    {
        var fileName = storageUrl.Replace("local://", string.Empty);
        var filePath = Path.GetFullPath(Path.Combine(_basePath, fileName));
        EnsureWithinBase(filePath);

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"File not found: {fileName}");

        Stream stream = File.OpenRead(filePath);
        return Task.FromResult(stream);
    }

    private void EnsureWithinBase(string resolvedPath)
    {
        // Normalize the base path once for comparison
        var normalizedBase = Path.GetFullPath(_basePath);
        if (!resolvedPath.StartsWith(normalizedBase + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            && !resolvedPath.Equals(normalizedBase, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Access to the requested path is not permitted.");
        }
    }
}
