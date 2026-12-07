using FluentValidation;
using RuTeams.Application.Contracts.Auth;

namespace RuTeams.Application.Validators.Auth;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("'Email' must not be empty.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("'Password' must not be empty.");
    }
}