using FluentValidation;
using RuTeams.Application.Contracts.Teams;

namespace RuTeams.Application.Validators.Teams;

public sealed class CreateTeamRequestValidator : AbstractValidator<CreateTeamRequest>
{
    public CreateTeamRequestValidator() =>
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("'Name' must not be empty.")
            .Length(1, 100).WithMessage("'Name' must be between 1 and 100 characters.");
}