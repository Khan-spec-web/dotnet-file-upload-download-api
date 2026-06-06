namespace FileUploadDownloadApi.Models;

/// <summary>
/// Stores metadata for an uploaded file.
/// </summary>
public class FileMetadata
{
    /// <summary>The unique identifier for the file.</summary>
    public string FileId { get; init; } = string.Empty;

    /// <summary>The original name of the uploaded file.</summary>
    public string OriginalFileName { get; init; } = string.Empty;

    /// <summary>The stored file name on disk (GUID-based).</summary>
    public string StoredFileName { get; init; } = string.Empty;

    /// <summary>The content type (MIME type) of the file.</summary>
    public string ContentType { get; init; } = string.Empty;

    /// <summary>The size of the file in bytes.</summary>
    public long SizeBytes { get; init; }

    /// <summary>The UTC timestamp when the file was uploaded.</summary>
    public DateTime UploadedAt { get; init; }
}
