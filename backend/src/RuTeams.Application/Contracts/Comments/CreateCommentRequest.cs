namespace RuTeams.Application.Contracts.Comments;

public sealed record CreateCommentRequest(string Content, IReadOnlyList<Guid> FileIds);