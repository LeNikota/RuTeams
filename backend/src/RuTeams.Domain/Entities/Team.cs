using RuTeams.Domain.Common;

namespace RuTeams.Domain.Entities;

public sealed class Team : Entity
{
    private Team() { }

    public string Name { get; private set; } = "";
    public string InviteCode { get; private set; } = "";
    public Guid CreatedByUserId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public ICollection<TeamMember> Members { get; private set; } = [];
    public ICollection<Channel> Channels { get; private set; } = [];

    public static Team Create(string name, Guid createdByUserId, string inviteCode, DateTime utcNow) =>
        new()
        {
            Name = name.Trim(),
            CreatedByUserId = createdByUserId,
            InviteCode = inviteCode,
            CreatedAtUtc = utcNow
        };

    public void Rename(string name) => Name = name.Trim();

    public void RegenerateInviteCode(string code) => InviteCode = code;
}