using FluentValidation;
using RuTeams.Application.Contracts.Channels;

namespace RuTeams.Application.Validators.Channels;

public sealed class UpdateChannelRequestValidator : AbstractValidator<UpdateChannelRequest>
{
    public UpdateChannelRequestValidator() =>
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("'Name' must not be empty.")
            .Length(1, 100).WithMessage("'Name' must be between 1 and 100 characters.");
}