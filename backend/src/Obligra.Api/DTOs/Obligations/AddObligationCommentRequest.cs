namespace Obligra.Api.DTOs.Obligations;

// Use a narrow input type for the comment body rather than accepting a persisted comment.
public sealed class AddObligationCommentRequest
{
    public string Body { get; set; } = string.Empty;
}
