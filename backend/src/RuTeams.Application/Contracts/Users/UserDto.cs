namespace RuTeams.Application.Contracts.Users;

public sealed record UserDto(Guid Id, string Email, string DisplayName, string Role, DateTime CreatedAtUtc);