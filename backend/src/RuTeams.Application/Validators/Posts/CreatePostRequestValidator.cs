using FluentValidation;
using RuTeams.Application.Contracts.Posts;

namespace RuTeams.Application.Validators.Posts;

public sealed class CreatePostRequestValidator : AbstractValidator<CreatePostRequest>
{
    public CreatePostRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("'Title' must not be empty.")
            .Length(1, 200).WithMessage("'Title' must be between 1 and 200 characters.");

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("'Content' must not be empty.")
            .Length(1, 10000).WithMessage("'Content' must be between 1 and 10000 characters.");

        RuleFor(x => x.FileIds).ValidFileIds();
    }
}