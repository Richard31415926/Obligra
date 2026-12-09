using FluentValidation;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Exceptions;

namespace Obligra.Api.Validators;

// Reject malformed exception requests before evaluating any operational impact.
public sealed class CreateExceptionRequestValidator : AbstractValidator<CreateExceptionRequest>
{
    public CreateExceptionRequestValidator()
    {
        RuleFor(x => x.ObligationId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Justification).NotEmpty().MaximumLength(2000);

        RuleFor(x => x.RequestedDueDate)
            .NotNull()
            .When(x => x.Type == ExceptionType.Extension)
            .WithMessage("Requested due date is required for extension requests.");
    }
}
