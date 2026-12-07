namespace RuTeams.Application.Contracts.Users;

public sealed record UserSummaryDto(Guid Id, string DisplayName, string Email);