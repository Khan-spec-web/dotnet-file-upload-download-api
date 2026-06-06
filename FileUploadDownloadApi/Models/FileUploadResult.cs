namespace FileUploadDownloadApi.Models;

/// <summary>
/// Represents the result of a file upload operation.
/// </summary>
public class FileUploadResult
{
    /// <summary>The unique identifier assigned to the uploaded file.</summary>
    public string FileId { get; init; } = string.Empty;

    /// <summary>The original name of the uploaded file.</summary>
    public string OriginalFileName { get; init; } = string.Empty;

    /// <summary>The stored file name (GUID-based, safe for the file system).</summary>
    public string StoredFileName { get; init; } = string.Empty;

    /// <summary>The content type (MIME type) of the uploaded file.</summary>
    public string ContentType { get; init; } = string.Empty;

    /// <summary>The size of the uploaded file in bytes.</summary>
    public long SizeBytes { get; init; }

    /// <summary>The UTC timestamp when the file was uploaded.</summary>
    public DateTime UploadedAt { get; init; }

    /// <summary>The relative download URL for the file.</summary>
    public string DownloadUrl { get; init; } = string.Empty;
}
