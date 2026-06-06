namespace FileUploadDownloadApi.Models;

/// <summary>
/// A generic wrapper for API responses providing consistent structure.
/// </summary>
/// <typeparam name="T">The type of the response payload.</typeparam>
public class ApiResponse<T>
{
    /// <summary>Indicates whether the request was successful.</summary>
    public bool Success { get; init; }

    /// <summary>A human-readable message describing the result.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>The response payload (null on failure).</summary>
    public T? Data { get; init; }

    /// <summary>Creates a successful response with data.</summary>
    public static ApiResponse<T> Ok(T data, string message = "Success") =>
        new() { Success = true, Message = message, Data = data };

    /// <summary>Creates a failed response with an error message.</summary>
    public static ApiResponse<T> Fail(string message) =>
        new() { Success = false, Message = message, Data = default };
}
