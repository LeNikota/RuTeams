using FluentValidation;
using RuTeams.Application.Contracts.Users;

namespace RuTeams.Application.Validators.Users;

public sealed class ChangeRoleRequestValidator : AbstractValidator<ChangeRoleRequest>
{
    public ChangeRoleRequestValidator() =>
        RuleFor(x => x.Role)
            .IsInEnum().WithMessage("'Role' must be a valid role.");
}