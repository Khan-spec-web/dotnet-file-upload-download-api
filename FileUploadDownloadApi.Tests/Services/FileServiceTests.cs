using FileUploadDownloadApi.Configuration;
using FileUploadDownloadApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Text;

namespace FileUploadDownloadApi.Tests.Services;

/// <summary>
/// Unit tests for <see cref="FileService"/> covering upload, download,
/// listing, metadata retrieval, deletion, and validation rules.
/// </summary>
public sealed class FileServiceTests : IDisposable
{
    private readonly string _testStorageDir;
    private readonly FileService _sut;

    public FileServiceTests()
    {
        // Use an isolated temp directory per test class run
        _testStorageDir = Path.Combine(Path.GetTempPath(), "FileServiceTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testStorageDir);

        var options = Options.Create(new FileUploadOptions
        {
            StorageDirectory = _testStorageDir,
            MaxFileSizeBytes = 5 * 1024 * 1024, // 5 MB in tests
            AllowedMimeTypes = ["text/plain", "image/jpeg", "application/pdf"]
        });

        _sut = new FileService(options, NullLogger<FileService>.Instance);
    }

    // ─── Upload ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task UploadAsync_ValidFile_ReturnsUploadResultWithFileId()
    {
        // Arrange
        var file = CreateFormFile("hello world", "test.txt", "text/plain");

        // Act
        var result = await _sut.UploadAsync(file);

        // Assert
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.FileId));
        Assert.Equal("test.txt", result.OriginalFileName);
        Assert.Equal("text/plain", result.ContentType);
        Assert.Contains(result.FileId, result.DownloadUrl);
    }

    [Fact]
    public async Task UploadAsync_ValidFile_PersistsFileToDisk()
    {
        // Arrange
        var file = CreateFormFile("disk persistence test", "persist.txt", "text/plain");

        // Act
        var result = await _sut.UploadAsync(file);

        // Assert
        var fullPath = Path.Combine(_testStorageDir, result.StoredFileName);
        Assert.True(File.Exists(fullPath), "File should exist on disk after upload.");
    }

    [Fact]
    public async Task UploadAsync_EmptyFile_ThrowsInvalidOperationException()
    {
        // Arrange
        var file = CreateFormFile(string.Empty, "empty.txt", "text/plain");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.UploadAsync(file));
    }

    [Fact]
    public async Task UploadAsync_ExceedsMaxSize_ThrowsInvalidOperationException()
    {
        // Arrange — 6 MB file, limit is 5 MB
        var largeContent = new string('x', 6 * 1024 * 1024);
        var file = CreateFormFile(largeContent, "large.txt", "text/plain");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.UploadAsync(file));
    }

    [Fact]
    public async Task UploadAsync_DisallowedMimeType_ThrowsInvalidOperationException()
    {
        // Arrange — video type is not in allow-list
        var file = CreateFormFile("video data", "clip.mp4", "video/mp4");

        // Act & Assert
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.UploadAsync(file));
        Assert.Contains("not allowed", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ─── Download ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task DownloadAsync_ExistingFile_ReturnsStreamAndMetadata()
    {
        // Arrange
        var content = "download me";
        var file = CreateFormFile(content, "download.txt", "text/plain");
        var uploaded = await _sut.UploadAsync(file);

        // Act
        var result = await _sut.DownloadAsync(uploaded.FileId);

        // Assert
        Assert.NotNull(result);
        var (stream, contentType, originalFileName) = result.Value;
        Assert.Equal("text/plain", contentType);
        Assert.Equal("download.txt", originalFileName);

        using var reader = new StreamReader(stream);
        var actualContent = await reader.ReadToEndAsync();
        Assert.Equal(content, actualContent);
    }

    [Fact]
    public async Task DownloadAsync_UnknownFileId_ReturnsNull()
    {
        // Act
        var result = await _sut.DownloadAsync("nonexistent-file-id");

        // Assert
        Assert.Null(result);
    }

    // ─── List ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task ListAsync_AfterMultipleUploads_ReturnsAllFiles()
    {
        // Arrange
        var fileA = CreateFormFile("file a", "a.txt", "text/plain");
        var fileB = CreateFormFile("file b", "b.txt", "text/plain");
        await _sut.UploadAsync(fileA);
        await _sut.UploadAsync(fileB);

        // Act
        var list = await _sut.ListAsync();

        // Assert — may contain files from other tests if state leaks, so check >=2
        Assert.True(list.Count >= 2);
    }

    // ─── Get Metadata ─────────────────────────────────────────────────────────

    [Fact]
    public async Task GetMetadataAsync_ExistingFile_ReturnsCorrectMetadata()
    {
        // Arrange
        var file = CreateFormFile("meta check", "meta.txt", "text/plain");
        var uploaded = await _sut.UploadAsync(file);

        // Act
        var meta = await _sut.GetMetadataAsync(uploaded.FileId);

        // Assert
        Assert.NotNull(meta);
        Assert.Equal("meta.txt", meta.OriginalFileName);
        Assert.Equal("text/plain", meta.ContentType);
        Assert.Equal(uploaded.FileId, meta.FileId);
    }

    [Fact]
    public async Task GetMetadataAsync_UnknownFileId_ReturnsNull()
    {
        // Act
        var meta = await _sut.GetMetadataAsync("does-not-exist");

        // Assert
        Assert.Null(meta);
    }

    // ─── Delete ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_ExistingFile_ReturnsTrueAndRemovesFile()
    {
        // Arrange
        var file = CreateFormFile("delete me", "delete.txt", "text/plain");
        var uploaded = await _sut.UploadAsync(file);
        var fullPath = Path.Combine(_testStorageDir, uploaded.StoredFileName);
        Assert.True(File.Exists(fullPath));

        // Act
        var deleted = await _sut.DeleteAsync(uploaded.FileId);

        // Assert
        Assert.True(deleted);
        Assert.False(File.Exists(fullPath), "Physical file should be removed after deletion.");

        var meta = await _sut.GetMetadataAsync(uploaded.FileId);
        Assert.Null(meta);
    }

    [Fact]
    public async Task DeleteAsync_UnknownFileId_ReturnsFalse()
    {
        // Act
        var deleted = await _sut.DeleteAsync("ghost-file-id");

        // Assert
        Assert.False(deleted);
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    private static IFormFile CreateFormFile(string content, string fileName, string contentType)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    public void Dispose()
    {
        // Clean up test storage directory
        if (Directory.Exists(_testStorageDir))
        {
            Directory.Delete(_testStorageDir, recursive: true);
        }
    }
}
