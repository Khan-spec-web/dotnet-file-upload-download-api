using FileUploadDownloadApi.Configuration;
using FileUploadDownloadApi.Models;
using Microsoft.Extensions.Options;

namespace FileUploadDownloadApi.Services;

/// <summary>
/// Handles file upload, download, listing, and deletion using local disk storage.
/// In production, replace the storage backend with Azure Blob Storage, AWS S3, etc.
/// </summary>
public sealed class FileService : IFileService
{
    private readonly FileUploadOptions _options;
    private readonly ILogger<FileService> _logger;

    // In-memory metadata store. In production, persist to a database.
    private static readonly Dictionary<string, FileMetadata> _metadata = new();
    private static readonly SemaphoreSlim _lock = new(1, 1);

    public FileService(IOptions<FileUploadOptions> options, ILogger<FileService> logger)
    {
        _options = options.Value;
        _logger = logger;

        // Ensure storage directory exists on startup
        if (!Directory.Exists(_options.StorageDirectory))
        {
            Directory.CreateDirectory(_options.StorageDirectory);
        }
    }

    /// <inheritdoc />
    public async Task<FileUploadResult> UploadAsync(IFormFile file)
    {
        // 1. Validate file size
        if (file.Length == 0)
            throw new InvalidOperationException("File is empty.");

        if (file.Length > _options.MaxFileSizeBytes)
            throw new InvalidOperationException(
                $"File exceeds maximum allowed size of {_options.MaxFileSizeBytes / 1024 / 1024} MB.");

        // 2. Validate MIME type (if allow-list is configured)
        if (_options.AllowedMimeTypes.Length > 0 &&
            !_options.AllowedMimeTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"File type '{file.ContentType}' is not allowed. " +
                $"Allowed types: {string.Join(", ", _options.AllowedMimeTypes)}");
        }

        // 3. Generate safe, unique file name (never trust the original name for storage)
        var fileId = Guid.NewGuid().ToString("N");
        var extension = Path.GetExtension(file.FileName);
        var storedFileName = $"{fileId}{extension}";
        var fullPath = Path.Combine(_options.StorageDirectory, storedFileName);

        // 4. Stream file to disk (avoids loading the entire file into memory)
        await using (var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream);
        }

        _logger.LogInformation(
            "File uploaded: {FileId} | {OriginalName} | {SizeBytes} bytes",
            fileId, file.FileName, file.Length);

        // 5. Store metadata
        var meta = new FileMetadata
        {
            FileId = fileId,
            OriginalFileName = file.FileName,
            StoredFileName = storedFileName,
            ContentType = file.ContentType,
            SizeBytes = file.Length,
            UploadedAt = DateTime.UtcNow
        };

        await _lock.WaitAsync();
        try
        {
            _metadata[fileId] = meta;
        }
        finally
        {
            _lock.Release();
        }

        return new FileUploadResult
        {
            FileId = fileId,
            OriginalFileName = meta.OriginalFileName,
            StoredFileName = storedFileName,
            ContentType = meta.ContentType,
            SizeBytes = meta.SizeBytes,
            UploadedAt = meta.UploadedAt,
            DownloadUrl = $"/api/files/{fileId}/download"
        };
    }

    /// <inheritdoc />
    public async Task<(Stream Stream, string ContentType, string OriginalFileName)?> DownloadAsync(string fileId)
    {
        await _lock.WaitAsync();
        FileMetadata? meta;
        try
        {
            _metadata.TryGetValue(fileId, out meta);
        }
        finally
        {
            _lock.Release();
        }

        if (meta is null)
        {
            _logger.LogWarning("Download requested for unknown file: {FileId}", fileId);
            return null;
        }

        var fullPath = Path.Combine(_options.StorageDirectory, meta.StoredFileName);
        if (!File.Exists(fullPath))
        {
            _logger.LogError("File metadata exists but physical file is missing: {Path}", fullPath);
            return null;
        }

        // FileShare.Read allows concurrent downloads of the same file
        var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return (stream, meta.ContentType, meta.OriginalFileName);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FileMetadata>> ListAsync()
    {
        await _lock.WaitAsync();
        try
        {
            return _metadata.Values.OrderByDescending(m => m.UploadedAt).ToList().AsReadOnly();
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<FileMetadata?> GetMetadataAsync(string fileId)
    {
        await _lock.WaitAsync();
        try
        {
            _metadata.TryGetValue(fileId, out var meta);
            return meta;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(string fileId)
    {
        await _lock.WaitAsync();
        FileMetadata? meta;
        try
        {
            _metadata.TryGetValue(fileId, out meta);
            if (meta is null) return false;
            _metadata.Remove(fileId);
        }
        finally
        {
            _lock.Release();
        }

        var fullPath = Path.Combine(_options.StorageDirectory, meta.StoredFileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _logger.LogInformation("File deleted: {FileId} | {StoredFileName}", fileId, meta.StoredFileName);
        }

        return true;
    }
}
