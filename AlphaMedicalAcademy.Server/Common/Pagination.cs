namespace AlphaMedicalAcademy.Server.Common;

public sealed class PaginationRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SortBy { get; set; }
    public string? SortOrder { get; set; } = "asc";
    public string? Search { get; set; }

    public const int MaxPageSize = 100;
    public const int DefaultPageSize = 20;

    public void Validate()
    {
        if (Page < 1) Page = 1;
        if (PageSize < 1) PageSize = DefaultPageSize;
        if (PageSize > MaxPageSize) PageSize = MaxPageSize;
        if (!string.Equals(SortOrder, "asc", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(SortOrder, "desc", StringComparison.OrdinalIgnoreCase))
        {
            SortOrder = "asc";
        }
    }

    public int Skip => (Page - 1) * PageSize;
}

public sealed record PaginatedResponse<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public required int TotalCount { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;

    public static PaginatedResponse<T> Create(IReadOnlyList<T> items, int totalCount, PaginationRequest request)
    {
        return new PaginatedResponse<T>
        {
            Items = items,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize,
        };
    }
}

public static class PaginationExtensions
{
    public static IQueryable<T> ApplyPagination<T>(this IQueryable<T> query, PaginationRequest request)
    {
        request.Validate();
        return query.Skip(request.Skip).Take(request.PageSize);
    }

    public static IQueryable<T> ApplySorting<T>(this IQueryable<T> query, PaginationRequest request, Dictionary<string, Func<IQueryable<T>, IOrderedQueryable<T>>> sortMappings)
    {
        if (!string.IsNullOrWhiteSpace(request.SortBy) && sortMappings.TryGetValue(request.SortBy, out var sortFunc))
        {
            var isDesc = string.Equals(request.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);
            return isDesc ? sortFunc(query).Reverse() : sortFunc(query);
        }
        return query;
    }
}