namespace RuTeams.Application.Contracts.Posts;

public sealed record UpdatePostRequest(string Title, string Content, IReadOnlyList<Guid> FileIds);