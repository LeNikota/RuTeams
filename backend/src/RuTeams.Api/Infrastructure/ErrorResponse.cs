namespace RuTeams.Api.Infrastructure;

public sealed record ErrorResponse(string Code, string Message, IReadOnlyDictionary<string, string[]>? Errors = null);