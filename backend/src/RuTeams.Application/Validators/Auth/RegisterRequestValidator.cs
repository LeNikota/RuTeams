using FluentValidation;
using RuTeams.Application.Contracts.Auth;

namespace RuTeams.Application.Validators.Auth;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("'Email' must not be empty.")
            .MaximumLength(256).WithMessage("'Email' must be at most 256 characters.")
            .EmailAddress().WithMessage("'Email' must be a valid email address.");

        RuleFor(x => x.DisplayName)
            .NotEmpty().WithMessage("'DisplayName' must not be empty.")
            .Length(1, 50).WithMessage("'DisplayName' must be between 1 and 50 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("'Password' must not be empty.")
            .Length(8, 128).WithMessage("'Password' must be between 8 and 128 characters.")
            .Matches("^(?=.*[A-Za-z])(?=.*\\d).+$").WithMessage("'Password' must contain at least one letter and one digit.");
    }
}