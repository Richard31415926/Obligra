namespace Obligra.Api.DTOs.Evidence;

public sealed class SubmitEvidenceRequest
{
    public Guid ObligationId { get; set; }
    public Guid? ObligationCycleId { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string EvidenceUri { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
}
