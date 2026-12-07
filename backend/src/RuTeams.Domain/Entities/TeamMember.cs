using RuTeams.Domain.Common;
using RuTeams.Domain.Enums;

namespace RuTeams.Domain.Entities;

public sealed class TeamMember : Entity
{
    private TeamMember() { }

    public Guid TeamId { get; private set; }
    public Guid UserId { get; private set; }
    public TeamRole Role { get; private set; }
    public DateTime JoinedAtUtc { get; private set; }

    public Team Team { get; private set; } = null!;
    public User User { get; private set; } = null!;

    public static TeamMember Create(Guid teamId, Guid userId, TeamRole role, DateTime utcNow) =>
        new()
        {
            TeamId = teamId,
            UserId = userId,
            Role = role,
            JoinedAtUtc = utcNow
        };

    public void ChangeRole(TeamRole role) => Role = role;
}