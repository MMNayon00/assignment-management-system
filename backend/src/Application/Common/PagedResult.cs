namespace Application.Common;

/// <summary>
/// One page of results plus the numbers the UI needs to draw pager controls.
/// Returned by every list endpoint that can grow without bound.
/// </summary>
/// <typeparam name="T">Item type, always a DTO — entities never leave the services.</typeparam>
public sealed class PagedResult<T>
{
    /// <summary>The rows for the requested page only.</summary>
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();

    /// <summary>1-based page number that was served.</summary>
    public int Page { get; init; }

    /// <summary>How many rows per page were requested.</summary>
    public int PageSize { get; init; }

    /// <summary>Total rows matching the filter across all pages — the basis for the pager.</summary>
    public int TotalCount { get; init; }

    /// <summary>Derived, not stored: total rows rounded up to whole pages. Guards against divide-by-zero.</summary>
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

/// <summary>
/// Base class for list query parameters, bound straight from the query string
/// (?page=2&amp;pageSize=50&amp;search=foo).
///
/// The properties self-correct instead of throwing: a caller passing page=0 or
/// pageSize=100000 quietly gets sane values. That keeps hostile or buggy clients
/// from asking for the entire table in one request.
/// </summary>
public class PageQuery
{
    /// <summary>Hard ceiling on page size, regardless of what the caller asks for.</summary>
    private const int MaxPageSize = 100;

    private int _page = 1;
    private int _pageSize = 20;

    /// <summary>1-based page number. Anything below 1 is clamped to 1.</summary>
    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    /// <summary>Rows per page. Out-of-range values fall back to the default of 20.</summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value is < 1 or > MaxPageSize ? 20 : value;
    }

    /// <summary>Optional free-text filter; each service decides which columns it searches.</summary>
    public string? Search { get; set; }
}
