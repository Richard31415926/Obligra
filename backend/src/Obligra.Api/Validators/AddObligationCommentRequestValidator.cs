using FluentValidation;
using Obligra.Api.DTOs.Obligations;

namespace Obligra.Api.Validators;

public sealed class AddObligationCommentRequestValidator : AbstractValidator<AddObligationCommentRequest>
{
    public AddObligationCommentRequestValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty()
            .MaximumLength(2000);
    }
}
