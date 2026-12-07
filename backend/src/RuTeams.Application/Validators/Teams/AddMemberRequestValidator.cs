using FluentValidation;
using RuTeams.Application.Contracts.Teams;

namespace RuTeams.Application.Validators.Teams;

public sealed class AddMemberRequestValidator : AbstractValidator<AddMemberRequest>
{
    public AddMemberRequestValidator() =>
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("'UserId' must not be empty.");
}