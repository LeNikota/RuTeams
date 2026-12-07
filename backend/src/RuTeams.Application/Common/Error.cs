namespace RuTeams.Application.Common;

public sealed record Error(string Code, string Message, ErrorType Type, IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static Error Validation(string field, string message) =>
        new("Validation", message, ErrorType.Validation, new Dictionary<string, string[]> { [field] = [message] });

    public static Error Validation(IReadOnlyDictionary<string, string[]> errors) =>
        new("Validation", "Validation failed.", ErrorType.Validation, errors);

    public static Error Unauthorized(string message) => new("Unauthorized", message, ErrorType.Unauthorized);

    public static Error Forbidden(string message) => new("Forbidden", message, ErrorType.Forbidden);

    public static Error NotFound(string message) => new("NotFound", message, ErrorType.NotFound);

    public static Error Conflict(string message) => new("Conflict", message, ErrorType.Conflict);
}