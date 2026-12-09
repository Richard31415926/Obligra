namespace Obligra.Api.DTOs.Common;

// Share the page number and page size contract across list endpoints.
public class PagedRequest
{
    private const int MaxPageSize = 200;

    public int Page { get; set; } = 1;

    private int _pageSize = 20;
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = Math.Clamp(value, 1, MaxPageSize);
    }

    public string? Search { get; set; }
    public string? SortBy { get; set; }
    public string? SortDirection { get; set; } = "desc";
}
