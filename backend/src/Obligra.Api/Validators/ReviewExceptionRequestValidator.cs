using FluentValidation;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Exceptions;

namespace Obligra.Api.Validators;

// Validate the shape of the decision before the workflow applies any approved deadline.
public sealed class ReviewExceptionRequestValidator : AbstractValidator<ReviewExceptionRequest>
{
    public ReviewExceptionRequestValidator()
    {
        RuleFor(x => x.Decision)
            .Must(x => x is ExceptionStatus.Approved or ExceptionStatus.Rejected)
            .WithMessage("Decision must be Approved or Rejected.");

        RuleFor(x => x.DecisionNotes)
            .MaximumLength(2000);
    }
}
