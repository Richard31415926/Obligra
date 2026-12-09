namespace Obligra.Api.DTOs.Common;

// Keep errors machine-readable and provide a trace ID for log correlation.
public sealed class ErrorResponse
{
    public required string Type { get; init; }
    public required string Title { get; init; }
    public required int Status { get; init; }
    public required string TraceId { get; init; }
    public object? Errors { get; init; }
}
