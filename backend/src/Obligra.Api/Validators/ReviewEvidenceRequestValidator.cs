using FluentValidation;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Evidence;

namespace Obligra.Api.Validators;

// Validate the decision payload before the workflow checks the submission's current state.
public sealed class ReviewEvidenceRequestValidator : AbstractValidator<ReviewEvidenceRequest>
{
    public ReviewEvidenceRequestValidator()
    {
        RuleFor(x => x.Decision).IsInEnum();

        RuleFor(x => x.RejectionReason)
            .NotEmpty()
            .When(x => x.Decision == EvidenceReviewStatus.Rejected)
            .WithMessage("Rejection reason is required when rejecting evidence.");

        RuleFor(x => x.Notes)
            .MaximumLength(2000);
    }
}
