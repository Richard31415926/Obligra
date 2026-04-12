using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Exceptions;

public sealed class ReviewExceptionRequest
{
    public ExceptionStatus Decision { get; set; }
    public string DecisionNotes { get; set; } = string.Empty;
    public DateOnly? ApprovedDueDate { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
}
