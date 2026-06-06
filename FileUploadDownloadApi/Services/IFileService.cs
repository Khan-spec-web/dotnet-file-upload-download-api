using FileUploadDownloadApi.Models;
using Microsoft.AspNetCore.Http;

namespace FileUploadDownloadApi.Services;

/// <summary>
/// Defines the contract for file upload, download, listing, and deletion.
/// </summary>
public interface IFileService
{
    /// <summary>
    /// Validates and saves an uploaded file to local storage.
    /// </summary>
    /// <param name="file">The uploaded file from the HTTP request.</param>
    /// <returns>Metadata about the saved file.</returns>
    Task<FileUploadResult> UploadAsync(IFormFile file);

    /// <summary>
    /// Returns a stream and content type for a previously uploaded file.
    /// </summary>
    /// <param name="fileId">The unique identifier of the file.</param>
    /// <returns>A tuple of (stream, contentType, originalFileName), or null if not found.</returns>
    Task<(Stream Stream, string ContentType, string OriginalFileName)?> DownloadAsync(string fileId);

    /// <summary>
    /// Returns metadata for all uploaded files.
    /// </summary>
    Task<IReadOnlyList<FileMetadata>> ListAsync();

    /// <summary>
    /// Retrieves metadata for a single file by ID.
    /// </summary>
    /// <param name="fileId">The unique identifier of the file.</param>
    Task<FileMetadata?> GetMetadataAsync(string fileId);

    /// <summary>
    /// Deletes an uploaded file and its metadata by ID.
    /// </summary>
    /// <param name="fileId">The unique identifier of the file to delete.</param>
    /// <returns>True if deleted successfully; false if not found.</returns>
    Task<bool> DeleteAsync(string fileId);
}
