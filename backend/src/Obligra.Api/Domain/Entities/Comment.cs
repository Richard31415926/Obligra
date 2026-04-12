namespace Obligra.Api.Domain.Entities;

public sealed class Comment : EntityBase
{
    public string ResourceType { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public Guid CreatedByUserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public Guid? ParentCommentId { get; set; }

    public User CreatedByUser { get; set; } = null!;
}
