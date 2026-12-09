using Obligra.Api.Domain.Enums;

namespace Obligra.Api.DTOs.Notifications;

// Include the linked resource so the client can navigate from an alert to its source.
public sealed class NotificationResponse
{
    public required Guid Id { get; init; }
    public required NotificationType Type { get; init; }
    public required string Title { get; init; }
    public required string Message { get; init; }
    public required string ResourceType { get; init; }
    public required string ResourceId { get; init; }
    public required bool IsRead { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset? DueAt { get; init; }
}
