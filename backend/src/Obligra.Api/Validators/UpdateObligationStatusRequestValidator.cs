using FluentValidation;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Obligations;

namespace Obligra.Api.Validators;

// Validate transition input before the workflow evaluates dependencies and evidence.
public sealed class UpdateObligationStatusRequestValidator : AbstractValidator<UpdateObligationStatusRequest>
{
    public UpdateObligationStatusRequestValidator()
    {
        RuleFor(x => x.Notes)
            .MaximumLength(2000);

        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x)
            .Must(x => x.Status != ObligationStatus.Satisfied || !string.IsNullOrWhiteSpace(x.Notes))
            .WithMessage("Notes are required when marking an obligation as satisfied.");
    }
}
