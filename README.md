# dotnet-file-upload-download-api

> A clean, production-ready File Upload & Download API built with ASP.NET Core and .NET 10 — covering IFormFile uploads, streamed downloads, file validation, MIME-type allow-listing, and Swagger UI.

[![Visit CodingDroplets](https://img.shields.io/badge/Website-codingdroplets.com-blue?style=for-the-badge&logo=google-chrome&logoColor=white)](https://codingdroplets.com/)
[![YouTube](https://img.shields.io/badge/YouTube-CodingDroplets-red?style=for-the-badge&logo=youtube&logoColor=white)](https://www.youtube.com/@CodingDroplets)
[![Patreon](https://img.shields.io/badge/Patreon-Support%20Us-orange?style=for-the-badge&logo=patreon&logoColor=white)](https://www.patreon.com/CodingDroplets)
[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-Support%20Us-yellow?style=for-the-badge&logo=buy-me-a-coffee&logoColor=black)](https://buymeacoffee.com/codingdroplets)
[![GitHub](https://img.shields.io/badge/GitHub-codingdroplets-black?style=for-the-badge&logo=github&logoColor=white)](http://github.com/codingdroplets/)

---

## 🚀 Support the Channel — Join on Patreon

If this sample saved you time, consider joining our Patreon community.
You'll get **exclusive .NET tutorials, premium code samples, and early access** to new content — all for the price of a coffee.

👉 **[Join CodingDroplets on Patreon](https://www.patreon.com/CodingDroplets)**

Prefer a one-time tip? [Buy us a coffee ☕](https://buymeacoffee.com/codingdroplets)

---

## 🎯 What You'll Learn

- How to accept file uploads via `IFormFile` in an ASP.NET Core Web API controller
- How to validate uploaded files: size limits, MIME type allow-listing, and empty file checks
- How to stream files from disk in a download endpoint using `FileStreamResult`
- How to manage file lifecycle (upload → list → metadata → delete)
- How to configure Kestrel and `FormOptions` for large file support (up to 50 MB)
- How to expose upload/download options through the Options pattern (`IOptions<T>`)
- How to write clean xUnit unit tests for a file service using in-memory `FormFile`

---

## 🗺️ Architecture Overview

```
Client (Swagger UI / HTTP)
        │
        ▼
┌─────────────────────────────────────┐
│         FilesController              │  ← ASP.NET Core Web API Controller
│                                     │
│  POST   /api/files/upload           │
│  GET    /api/files/{id}/download    │
│  GET    /api/files                  │
│  GET    /api/files/{id}             │
│  DELETE /api/files/{id}             │
└────────────────┬────────────────────┘
                 │ IFileService
                 ▼
┌─────────────────────────────────────┐
│           FileService                │  ← Business Logic Layer
│                                     │
│  • Validates size + MIME type       │
│  • Generates GUID-based file names  │
│  • Streams file to/from disk        │
│  • Maintains in-memory metadata*    │
└────────────────┬────────────────────┘
                 │
                 ▼
        📁 /Uploads Directory
         (local disk storage)

* In production: replace with SQL Server / MongoDB / Azure Blob Storage
```

---

## 📋 Summary Table

| Feature | Detail |
|---|---|
| Upload method | `POST /api/files/upload` (multipart/form-data) |
| Download method | `GET /api/files/{id}/download` (streams file) |
| Validation | Size limit (10 MB default) + MIME type allow-list |
| File naming | GUID-based (never exposes original name on disk) |
| Metadata | In-memory (per process); swap in a DB for production |
| Max request size | 50 MB (Kestrel + FormOptions) |
| Configuration | Fully driven by `FileUpload` section in `appsettings.json` |
| Framework | ASP.NET Core 10 / .NET 10 |
| Test coverage | 12 unit tests (xUnit) |

---

## 📁 Project Structure

```
dotnet-file-upload-download-api/
├── dotnet-file-upload-download-api.sln
│
├── FileUploadDownloadApi/                    ← Main Web API project
│   ├── Configuration/
│   │   └── FileUploadOptions.cs             ← Options bound from appsettings.json
│   ├── Controllers/
│   │   └── FilesController.cs               ← REST endpoints
│   ├── Models/
│   │   ├── ApiResponse.cs                   ← Generic wrapper for all responses
│   │   ├── FileMetadata.cs                  ← File metadata DTO
│   │   └── FileUploadResult.cs              ← Upload result DTO
│   ├── Properties/
│   │   └── launchSettings.json              ← Opens Swagger on startup
│   ├── Services/
│   │   ├── IFileService.cs                  ← Service contract
│   │   └── FileService.cs                   ← Disk-backed implementation
│   ├── appsettings.json                     ← Default configuration
│   └── Program.cs                           ← App bootstrap + DI
│
└── FileUploadDownloadApi.Tests/              ← xUnit test project
    └── Services/
        └── FileServiceTests.cs              ← 12 unit tests
```

---

## 🛠️ Prerequisites

| Tool | Version |
|---|---|
| .NET SDK | 10.0+ |
| IDE | Visual Studio 2022 / VS Code / Rider |

---

## ⚡ Quick Start

```bash
# 1. Clone the repository
git clone https://github.com/codingdroplets/dotnet-file-upload-download-api.git
cd dotnet-file-upload-download-api

# 2. Build the solution
dotnet build -c Release

# 3. Run the API
cd FileUploadDownloadApi
dotnet run

# 4. Open Swagger UI (auto-launches in Visual Studio)
# http://localhost:5289/swagger
```

---

## 🔧 How It Works

### 1. File Upload Flow

When a client sends a `POST /api/files/upload` request with a file in form-data:

```csharp
[HttpPost("upload")]
[Consumes("multipart/form-data")]
[RequestSizeLimit(50 * 1024 * 1024)]
public async Task<IActionResult> Upload(IFormFile file)
{
    if (file is null || file.Length == 0)
        return BadRequest(ApiResponse<FileUploadResult>.Fail("No file was provided or the file is empty."));

    var result = await _fileService.UploadAsync(file);

    return CreatedAtAction(nameof(GetMetadata),
        new { fileId = result.FileId },
        ApiResponse<FileUploadResult>.Ok(result, "File uploaded successfully."));
}
```

### 2. Validation Inside FileService

```csharp
// 1. Reject empty files
if (file.Length == 0)
    throw new InvalidOperationException("File is empty.");

// 2. Enforce size limit
if (file.Length > _options.MaxFileSizeBytes)
    throw new InvalidOperationException($"File exceeds maximum allowed size of {_options.MaxFileSizeBytes / 1024 / 1024} MB.");

// 3. Check MIME type allow-list
if (!_options.AllowedMimeTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
    throw new InvalidOperationException($"File type '{file.ContentType}' is not allowed.");
```

### 3. Safe Storage — GUID-based File Names

Never trust the original file name for storage. Generate a GUID-based name instead:

```csharp
var fileId = Guid.NewGuid().ToString("N");
var extension = Path.GetExtension(file.FileName);
var storedFileName = $"{fileId}{extension}";

// Stream the file to disk — avoids loading everything into memory
await using (var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
{
    await file.CopyToAsync(stream);
}
```

### 4. Streamed Download

```csharp
[HttpGet("{fileId}/download")]
public async Task<IActionResult> Download(string fileId)
{
    var result = await _fileService.DownloadAsync(fileId);
    if (result is null)
        return NotFound(...);

    var (stream, contentType, originalFileName) = result.Value;

    // FileStreamResult streams the file without buffering the whole thing in memory
    return File(stream, contentType, originalFileName);
}
```

### 5. Configuration via Options Pattern

All upload settings live in `appsettings.json` and are bound via `IOptions<T>`:

```json
"FileUpload": {
  "StorageDirectory": "Uploads",
  "MaxFileSizeBytes": 10485760,
  "AllowedMimeTypes": [
    "image/jpeg",
    "image/png",
    "image/gif",
    "image/webp",
    "application/pdf",
    "text/plain",
    "application/zip",
    "application/octet-stream"
  ]
}
```

---

## 📡 API Endpoints

| Method | Endpoint | Description | Success Status |
|---|---|---|---|
| `POST` | `/api/files/upload` | Upload a file (multipart/form-data) | `201 Created` |
| `GET` | `/api/files/{id}/download` | Download a file by ID | `200 OK` (file stream) |
| `GET` | `/api/files` | List all uploaded files with metadata | `200 OK` |
| `GET` | `/api/files/{id}` | Get metadata for a specific file | `200 OK` |
| `DELETE` | `/api/files/{id}` | Delete a file permanently | `200 OK` |

### Upload Request Example

```bash
curl -X POST "http://localhost:5289/api/files/upload" \
  -H "Content-Type: multipart/form-data" \
  -F "file=@/path/to/document.pdf"
```

### Upload Response Example

```json
{
  "success": true,
  "message": "File uploaded successfully.",
  "data": {
    "fileId": "a3f7c2d1e4b0",
    "originalFileName": "document.pdf",
    "storedFileName": "a3f7c2d1e4b0.pdf",
    "contentType": "application/pdf",
    "sizeBytes": 204800,
    "uploadedAt": "2026-06-06T06:00:00Z",
    "downloadUrl": "/api/files/a3f7c2d1e4b0/download"
  }
}
```

---

## 🧪 Running Tests

```bash
dotnet test -c Release
```

### Test Summary

| Test | Scenario | Expected Result |
|---|---|---|
| `UploadAsync_ValidFile_ReturnsUploadResultWithFileId` | Valid text file | Returns result with non-empty FileId |
| `UploadAsync_ValidFile_PersistsFileToDisk` | Valid text file | Physical file exists on disk |
| `UploadAsync_EmptyFile_ThrowsInvalidOperationException` | Empty file | Throws InvalidOperationException |
| `UploadAsync_ExceedsMaxSize_ThrowsInvalidOperationException` | 6 MB > 5 MB limit | Throws InvalidOperationException |
| `UploadAsync_DisallowedMimeType_ThrowsInvalidOperationException` | video/mp4 not allowed | Throws with "not allowed" message |
| `DownloadAsync_ExistingFile_ReturnsStreamAndMetadata` | Valid file ID | Returns stream + content type + name |
| `DownloadAsync_UnknownFileId_ReturnsNull` | Unknown ID | Returns null |
| `ListAsync_AfterMultipleUploads_ReturnsAllFiles` | 2 files uploaded | List count ≥ 2 |
| `GetMetadataAsync_ExistingFile_ReturnsCorrectMetadata` | Valid file ID | Returns matching metadata |
| `GetMetadataAsync_UnknownFileId_ReturnsNull` | Unknown ID | Returns null |
| `DeleteAsync_ExistingFile_ReturnsTrueAndRemovesFile` | Valid file ID | Returns true; file removed from disk |
| `DeleteAsync_UnknownFileId_ReturnsFalse` | Unknown ID | Returns false |

**Total: 12 tests — 12 passed ✅**

---

## 🤔 Key Concepts

### Why GUID-based File Names?

Using the original file name for disk storage is a security risk:
- Path traversal attacks (`../../etc/passwd`)
- Name collisions when multiple users upload files with the same name
- Exposing internal structure through predictable names

GUID names eliminate all of these. The original name is preserved in metadata and returned as `Content-Disposition` on download.

### IFormFile vs. Streaming — When to Use Which?

| Approach | Best For | Limitation |
|---|---|---|
| `IFormFile` (buffered) | Files < 30 MB, simple APIs | Entire file is loaded into temp storage |
| Streaming (`MultipartReader`) | Files > 30 MB, high throughput | More complex code |

This sample uses `IFormFile` — the right default for most APIs. For very large files, consider reading the multipart body directly via `MultipartReader`.

### Production Upgrade Path

| Concern | This Sample | Production Recommendation |
|---|---|---|
| Storage | Local disk | Azure Blob Storage / AWS S3 / GCS |
| Metadata | In-memory dictionary | SQL Server / PostgreSQL / MongoDB |
| Auth | None | API Key / JWT Bearer |
| Virus scan | None | ClamAV / Azure Defender |
| CDN delivery | None | Azure CDN / CloudFront |

---

## 🏷️ Technologies Used

- **.NET 10** — latest LTS runtime
- **ASP.NET Core Web API** — REST API framework
- **IFormFile** — built-in ASP.NET Core file upload abstraction
- **Options Pattern** (`IOptions<T>`) — strongly typed configuration
- **Swagger / Swashbuckle** — interactive API documentation
- **xUnit** — unit testing framework

---

## 📚 References

- [Upload files in ASP.NET Core — Microsoft Docs](https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads)
- [Options pattern in ASP.NET Core — Microsoft Docs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/options)
- [FileStreamResult — Microsoft Docs](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.mvc.filestreamresult)

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).

---

## 🔗 Connect with CodingDroplets

| Platform | Link |
|----------|------|
| 🌐 Website | https://codingdroplets.com/ |
| 📺 YouTube | https://www.youtube.com/@CodingDroplets |
| 🎁 Patreon | https://www.patreon.com/CodingDroplets |
| ☕ Buy Me a Coffee | https://buymeacoffee.com/codingdroplets |
| 💻 GitHub | http://github.com/codingdroplets/ |

> **Want more samples like this?** [Support us on Patreon](https://www.patreon.com/CodingDroplets) or [buy us a coffee ☕](https://buymeacoffee.com/codingdroplets) — every bit helps keep the content coming!
