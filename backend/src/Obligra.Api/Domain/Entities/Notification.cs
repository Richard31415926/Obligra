using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Domain.Entities;

// Persist a per-user alert and its read state.
public sealed class Notification : EntityBase
{
    public Guid UserId { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset? DueAt { get; set; }

    public User User { get; set; } = null!;
}
