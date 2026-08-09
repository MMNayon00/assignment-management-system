namespace Api.Common;

/// <summary>Consistent error envelope returned for every non-success response.</summary>
public sealed class ApiError
{
    // Always false — the presence of this shape is itself the signal that the call failed,
    // so the frontend can branch on one predictable field.
    public bool Success => false;
    public string Message { get; init; } = "An error occurred.";
    // Populated only by validation failures, where several fields can be wrong at once.
    // Otherwise empty, and Message alone carries the reason.
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public ApiError(string message, IReadOnlyList<string>? errors = null)
    {
        Message = message;
        Errors = errors ?? Array.Empty<string>();
    }
}
