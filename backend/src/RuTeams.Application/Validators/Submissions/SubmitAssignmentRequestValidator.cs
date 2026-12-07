using FluentValidation;
using RuTeams.Application.Contracts.Submissions;

namespace RuTeams.Application.Validators.Submissions;

public sealed class SubmitAssignmentRequestValidator : AbstractValidator<SubmitAssignmentRequest>
{
    public SubmitAssignmentRequestValidator()
    {
        RuleFor(x => x.Comment)
            .MaximumLength(2000).WithMessage("'Comment' must be at most 2000 characters.");

        RuleFor(x => x.FileIds).ValidFileIds();
    }
}