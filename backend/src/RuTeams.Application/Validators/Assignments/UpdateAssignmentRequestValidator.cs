using FluentValidation;
using RuTeams.Application.Contracts.Assignments;

namespace RuTeams.Application.Validators.Assignments;

public sealed class UpdateAssignmentRequestValidator : AbstractValidator<UpdateAssignmentRequest>
{
    public UpdateAssignmentRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("'Title' must not be empty.")
            .Length(1, 200).WithMessage("'Title' must be between 1 and 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("'Description' must not be empty.")
            .Length(1, 10000).WithMessage("'Description' must be between 1 and 10000 characters.");

        RuleFor(x => x.FileIds).ValidFileIds();
    }
}