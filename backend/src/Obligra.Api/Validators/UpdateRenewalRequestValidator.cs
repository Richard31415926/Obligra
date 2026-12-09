using FluentValidation;
using Obligra.Api.DTOs.Renewals;

namespace Obligra.Api.Validators;

// Validate the renewal update payload at the API boundary.
public sealed class UpdateRenewalRequestValidator : AbstractValidator<UpdateRenewalRequest>
{
    public UpdateRenewalRequestValidator()
    {
        RuleFor(x => x.NegotiationStatus).IsInEnum();
        RuleFor(x => x.RiskNotes).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.NextAction).MaximumLength(500);
    }
}
