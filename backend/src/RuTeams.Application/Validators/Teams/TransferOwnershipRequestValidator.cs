using FluentValidation;
using RuTeams.Application.Contracts.Teams;

namespace RuTeams.Application.Validators.Teams;

public sealed class TransferOwnershipRequestValidator : AbstractValidator<TransferOwnershipRequest>
{
    public TransferOwnershipRequestValidator() =>
        RuleFor(x => x.NewOwnerUserId)
            .NotEmpty().WithMessage("'NewOwnerUserId' must not be empty.");
}