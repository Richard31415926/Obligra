using FluentValidation;
using Obligra.Api.DTOs.Contracts;

namespace Obligra.Api.Validators;

// Reject incomplete contract input before it reaches persistence.
public sealed class CreateContractRequestValidator : AbstractValidator<CreateContractRequest>
{
    public CreateContractRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ContractNumber).NotEmpty().MaximumLength(80);
        RuleFor(x => x.RenewalTerms).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.GoverningRegion).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Summary).MaximumLength(4000);
        RuleFor(x => x.NoticePeriodDays).InclusiveBetween(1, 365);
        RuleFor(x => x.ExpirationDate)
            .GreaterThan(x => x.EffectiveDate)
            .WithMessage("Expiration date must be after effective date.");
    }
}
