using FluentValidation;
using Obligra.Api.DTOs.Evidence;

namespace Obligra.Api.Validators;

// Validate evidence metadata at the API boundary; business rules run in the workflow service.
public sealed class SubmitEvidenceRequestValidator : AbstractValidator<SubmitEvidenceRequest>
{
    public SubmitEvidenceRequestValidator()
    {
        RuleFor(x => x.ObligationId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(256);
        RuleFor(x => x.EvidenceUri).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.MimeType).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
