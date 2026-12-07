using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Users;

namespace RuTeams.Application.Contracts.Comments;

public sealed record CommentDto(
    Guid Id,
    UserSummaryDto Author,
    string Content,
    Guid? PostId,
    Guid? AssignmentId,
    IReadOnlyList<FileDto> Files,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);