using FluentValidation;
using RuTeams.Application.Common;

namespace RuTeams.Application.Validators;

public static class FileIdsRules
{
    public static IRuleBuilderOptions<T, IReadOnlyList<Guid>> ValidFileIds<T>(this IRuleBuilder<T, IReadOnlyList<Guid>> rule) =>
        rule
            .Must(ids => ids is null || ids.Count <= FileRules.MaxFilesPerEntity)
            .WithMessage($"fileIds must contain at most {FileRules.MaxFilesPerEntity} items.")
            .Must(ids => ids is null || ids.Distinct().Count() == ids.Count)
            .WithMessage("fileIds must not contain duplicates.")
            .OverridePropertyName("fileIds");
}