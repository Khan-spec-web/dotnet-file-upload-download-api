using FileUploadDownloadApi.Models;
using FileUploadDownloadApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace FileUploadDownloadApi.Controllers;

/// <summary>
/// Provides endpoints for uploading, downloading, listing, and deleting files.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class FilesController : ControllerBase
{
    private readonly IFileService _fileService;
    private readonly ILogger<FilesController> _logger;

    public FilesController(IFileService fileService, ILogger<FilesController> logger)
    {
        _fileService = fileService;
        _logger = logger;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // POST /api/files/upload
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Uploads a single file. Supports multipart/form-data.
    /// </summary>
    /// <param name="file">The file to upload (sent as form-data field named "file").</param>
    /// <returns>Upload result including the file ID and a download URL.</returns>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(50 * 1024 * 1024)] // 50 MB Kestrel limit for this endpoint
    [ProducesResponseType(typeof(ApiResponse<FileUploadResult>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<FileUploadResult>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest(ApiResponse<FileUploadResult>.Fail("No file was provided or the file is empty."));

        try
        {
            var result = await _fileService.UploadAsync(file);
            return CreatedAtAction(
                nameof(GetMetadata),
                new { fileId = result.FileId },
                ApiResponse<FileUploadResult>.Ok(result, "File uploaded successfully."));
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Upload validation failed");
            return BadRequest(ApiResponse<FileUploadResult>.Fail(ex.Message));
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /api/files/{fileId}/download
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Downloads a previously uploaded file by its unique ID.
    /// The response uses the original file name as the Content-Disposition header value.
    /// </summary>
    /// <param name="fileId">The unique file identifier returned by the upload endpoint.</param>
    [HttpGet("{fileId}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(string fileId)
    {
        var result = await _fileService.DownloadAsync(fileId);

        if (result is null)
            return NotFound(ApiResponse<object>.Fail($"File '{fileId}' was not found."));

        var (stream, contentType, originalFileName) = result.Value;

        // Return the file stream; FileStreamResult handles disposal automatically
        return File(stream, contentType, originalFileName);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /api/files
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Lists metadata for all uploaded files, ordered by most recently uploaded.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<FileMetadata>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAll()
    {
        var files = await _fileService.ListAsync();
        return Ok(ApiResponse<IReadOnlyList<FileMetadata>>.Ok(files, $"{files.Count} file(s) found."));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /api/files/{fileId}
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns metadata for a single uploaded file by its unique ID.
    /// </summary>
    /// <param name="fileId">The unique file identifier.</param>
    [HttpGet("{fileId}")]
    [ProducesResponseType(typeof(ApiResponse<FileMetadata>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<FileMetadata>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMetadata(string fileId)
    {
        var meta = await _fileService.GetMetadataAsync(fileId);

        if (meta is null)
            return NotFound(ApiResponse<FileMetadata>.Fail($"File '{fileId}' was not found."));

        return Ok(ApiResponse<FileMetadata>.Ok(meta));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // DELETE /api/files/{fileId}
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Deletes an uploaded file and its metadata permanently.
    /// </summary>
    /// <param name="fileId">The unique file identifier.</param>
    [HttpDelete("{fileId}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string fileId)
    {
        var deleted = await _fileService.DeleteAsync(fileId);

        if (!deleted)
            return NotFound(ApiResponse<object>.Fail($"File '{fileId}' was not found."));

        return Ok(ApiResponse<object>.Ok(new { }, "File deleted successfully."));
    }
}
