namespace Obligra.Api.Domain.Entities;

public sealed class ContractDocument : EntityBase
{
    public Guid ContractId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public Guid UploadedByUserId { get; set; }
    public DateTimeOffset UploadedAt { get; set; } = DateTimeOffset.UtcNow;

    public Contract Contract { get; set; } = null!;
}
