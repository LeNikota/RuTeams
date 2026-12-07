namespace RuTeams.Application.Contracts.Teams;

public sealed record TeamMemberDto(Guid UserId, string DisplayName, string Email, string Role, DateTime JoinedAtUtc);