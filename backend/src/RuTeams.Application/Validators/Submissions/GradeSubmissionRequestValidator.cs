using FluentValidation;
using RuTeams.Application.Contracts.Submissions;

namespace RuTeams.Application.Validators.Submissions;

public sealed class GradeSubmissionRequestValidator : AbstractValidator<GradeSubmissionRequest>
{
    public GradeSubmissionRequestValidator()
    {
        RuleFor(x => x.Grade)
            .InclusiveBetween(1, 5).WithMessage("'Grade' must be between 1 and 5.");

        RuleFor(x => x.Comment)
            .MaximumLength(2000).WithMessage("'Comment' must be at most 2000 characters.");
    }
}