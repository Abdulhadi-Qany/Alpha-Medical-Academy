using System.Text.Json.Serialization;

namespace AlphaMedicalAcademy.Server.Common;

public sealed record ApiResponse<T>
{
    [JsonPropertyName("data")]
    public T? Data { get; init; }

    [JsonPropertyName("meta")]
    public ResponseMeta? Meta { get; init; }

    public static ApiResponse<T> Success(T data, string? traceId = null) => new()
    {
        Data = data,
        Meta = new ResponseMeta { TraceId = traceId, Timestamp = DateTimeOffset.UtcNow }
    };

    public static ApiResponse<T> Error(string message, int status, string? traceId = null, object? errors = null) => new()
    {
        Data = default,
        Meta = new ResponseMeta
        {
            TraceId = traceId,
            Timestamp = DateTimeOffset.UtcNow,
            Error = new ErrorMeta { Message = message, Status = status, Errors = errors }
        }
    };
}

public sealed record ResponseMeta
{
    [JsonPropertyName("traceId")]
    public string? TraceId { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; }

    [JsonPropertyName("error")]
    public ErrorMeta? Error { get; init; }
}

public sealed record ErrorMeta
{
    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    [JsonPropertyName("status")]
    public int Status { get; init; }

    [JsonPropertyName("errors")]
    public object? Errors { get; init; }
}

public sealed record PaginatedApiResponse<T>
{
    [JsonPropertyName("items")]
    public required IReadOnlyList<T> Items { get; init; }

    [JsonPropertyName("pagination")]
    public required PaginationMeta Pagination { get; init; }

    [JsonPropertyName("meta")]
    public ResponseMeta? Meta { get; init; }

    public static PaginatedApiResponse<T> Create(IReadOnlyList<T> items, int totalCount, int page, int pageSize, string? traceId = null)
    {
        return new PaginatedApiResponse<T>
        {
            Items = items,
            Pagination = new PaginationMeta
            {
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
            },
            Meta = new ResponseMeta { TraceId = traceId, Timestamp = DateTimeOffset.UtcNow }
        };
    }
}

public sealed record PaginationMeta
{
    [JsonPropertyName("totalCount")]
    public int TotalCount { get; init; }

    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; init; }

    [JsonPropertyName("totalPages")]
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

    [JsonPropertyName("hasNextPage")]
    public bool HasNextPage => Page < TotalPages;

    [JsonPropertyName("hasPreviousPage")]
    public bool HasPreviousPage => Page > 1;
}