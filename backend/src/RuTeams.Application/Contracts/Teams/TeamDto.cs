namespace RuTeams.Application.Contracts.Teams;

public sealed record TeamDto(Guid Id, string Name, string? InviteCode, string? MyRole, int MemberCount, DateTime CreatedAtUtc);