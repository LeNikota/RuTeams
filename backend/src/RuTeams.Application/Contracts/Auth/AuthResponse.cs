using RuTeams.Application.Contracts.Users;

namespace RuTeams.Application.Contracts.Auth;

public sealed record AuthResponse(string Token, DateTime ExpiresAtUtc, UserDto User);