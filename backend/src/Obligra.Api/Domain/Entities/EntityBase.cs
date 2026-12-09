namespace Obligra.Api.Domain.Entities;

// Share identity, timestamps, soft-delete metadata and a concurrency token.
public abstract class EntityBase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DeletedAt { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
