using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Exceptions;

// Describe the requested change and justification separately from any approval.
public sealed class CreateExceptionRequest
{
    public Guid ObligationId { get; set; }
    public Guid? ObligationCycleId { get; set; }
    public ExceptionType Type { get; set; }
    public DateOnly? RequestedDueDate { get; set; }
    public string Justification { get; set; } = string.Empty;
}
