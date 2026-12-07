using FluentValidation;
using RuTeams.Application.Contracts.Teams;

namespace RuTeams.Application.Validators.Teams;

public sealed class JoinTeamRequestValidator : AbstractValidator<JoinTeamRequest>
{
    public JoinTeamRequestValidator() =>
        RuleFor(x => x.InviteCode)
            .NotEmpty().WithMessage("'InviteCode' must not be empty.")
            .Length(8).WithMessage("'InviteCode' must be 8 characters long.");
}