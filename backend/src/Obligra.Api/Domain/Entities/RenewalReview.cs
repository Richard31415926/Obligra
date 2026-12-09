namespace Obligra.Api.Domain.Entities;

// Keep a dated review record separate from the current renewal state.
public sealed class RenewalReview : EntityBase
{
    public Guid RenewalRecordId { get; set; }
    public Guid ReviewerUserId { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;

    public RenewalRecord RenewalRecord { get; set; } = null!;
    public User ReviewerUser { get; set; } = null!;
}
