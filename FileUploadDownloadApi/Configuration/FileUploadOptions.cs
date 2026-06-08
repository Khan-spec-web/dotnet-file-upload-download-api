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
    /// Allowed MIME types. Configured exclusively via appsettings.json.
    /// Default is empty — the .NET configuration binder appends to non-empty
    /// defaults rather than replacing them, so in-code defaults would duplicate
    /// every entry from appsettings.json. appsettings.json is the single source
    /// of truth for this list.
    /// </summary>
    public string[] AllowedMimeTypes { get; set; } = []; // config is authoritative
}
