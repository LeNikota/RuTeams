namespace RuTeams.Application.Contracts.Posts;

public sealed record CreatePostRequest(string Title, string Content, IReadOnlyList<Guid> FileIds);