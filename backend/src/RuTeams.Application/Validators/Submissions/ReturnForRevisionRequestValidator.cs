using FluentValidation;
using RuTeams.Application.Contracts.Submissions;

namespace RuTeams.Application.Validators.Submissions;

public sealed class ReturnForRevisionRequestValidator : AbstractValidator<ReturnForRevisionRequest>
{
    public ReturnForRevisionRequestValidator() =>
        RuleFor(x => x.Comment)
            .NotEmpty().WithMessage("'Comment' must not be empty.")
            .Length(1, 2000).WithMessage("'Comment' must be between 1 and 2000 characters.");
}