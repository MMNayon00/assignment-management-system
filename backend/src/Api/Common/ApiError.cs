namespace Api.Common;

/// <summary>Consistent error envelope returned for every non-success response.</summary>
public sealed class ApiError
{
    public bool Success => false;
    public string Message { get; init; } = "An error occurred.";
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public ApiError(string message, IReadOnlyList<string>? errors = null)
    {
        Message = message;
        Errors = errors ?? Array.Empty<string>();
    }
}
