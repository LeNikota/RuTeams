using RuTeams.Domain.Enums;

namespace RuTeams.Application.Contracts.Users;

public sealed record ChangeRoleRequest(UserRole Role);