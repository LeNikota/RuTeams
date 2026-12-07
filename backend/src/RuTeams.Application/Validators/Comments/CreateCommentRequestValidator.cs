using FluentValidation;
using RuTeams.Application.Contracts.Comments;

namespace RuTeams.Application.Validators.Comments;

public sealed class CreateCommentRequestValidator : AbstractValidator<CreateCommentRequest>
{
    public CreateCommentRequestValidator()
    {
        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("'Content' must not be empty.")
            .Length(1, 2000).WithMessage("'Content' must be between 1 and 2000 characters.");

        RuleFor(x => x.FileIds).ValidFileIds();
    }
}