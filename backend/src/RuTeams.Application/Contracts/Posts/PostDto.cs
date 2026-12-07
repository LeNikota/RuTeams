using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Users;

namespace RuTeams.Application.Contracts.Posts;

public sealed record PostDto(
    Guid Id,
    Guid ChannelId,
    UserSummaryDto Author,
    string Title,
    string Content,
    IReadOnlyList<FileDto> Files,
    int CommentsCount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);