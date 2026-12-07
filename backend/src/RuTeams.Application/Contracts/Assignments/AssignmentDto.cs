using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Users;

namespace RuTeams.Application.Contracts.Assignments;

public sealed record AssignmentDto(
    Guid Id,
    Guid ChannelId,
    UserSummaryDto Author,
    string Title,
    string Description,
    DateTime? DeadlineUtc,
    IReadOnlyList<FileDto> Files,
    string MyStatus,
    int SubmissionCount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);