using FluentValidation;
using Obligra.Api.DTOs.Obligations;

namespace Obligra.Api.Validators;

// Validate the comment body before submitting it to persistence.
public sealed class AddObligationCommentRequestValidator : AbstractValidator<AddObligationCommentRequest>
{
    public AddObligationCommentRequestValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty()
            .MaximumLength(2000);
    }
}
