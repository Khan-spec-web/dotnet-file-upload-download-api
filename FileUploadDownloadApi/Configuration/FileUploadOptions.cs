namespace FileUploadDownloadApi.Configuration;

/// <summary>
/// Configuration options for file upload behaviour.
/// Bind to the "FileUpload" section in appsettings.json.
/// </summary>
public class FileUploadOptions
{
    public const string SectionName = "FileUpload";

    /// <summary>
    /// Absolute or relative path to the directory where uploaded files are stored.
    /// Defaults to "Uploads" in the content root.
    /// </summary>
    public string StorageDirectory { get; set; } = "Uploads";

    /// <summary>
    /// Maximum allowed file size in bytes. Defaults to 10 MB.
    /// </summary>
    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024; // 10 MB

    /// <summary>
    /// Comma-separated list of allowed MIME types.
    /// Leave empty to allow all types (not recommended for production).
    /// </summary>
    public string[] AllowedMimeTypes { get; set; } =
    [
        "image/jpeg",
        "image/png",
        "image/gif",
        "image/webp",
        "application/pdf",
        "text/plain",
        "application/zip",
        "application/octet-stream"
    ];
}
