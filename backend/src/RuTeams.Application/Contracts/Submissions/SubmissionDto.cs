using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Users;

namespace RuTeams.Application.Contracts.Submissions;

public sealed record SubmissionDto(
    Guid AssignmentId,
    UserSummaryDto Student,
    string Status,
    string? StatusBeforeReview,
    string Comment,
    IReadOnlyList<FileDto> Files,
    DateTime SubmittedAtUtc,
    int? Grade,
    string? ReviewComment,
    DateTime? ReviewedAtUtc,
    bool IsLate);