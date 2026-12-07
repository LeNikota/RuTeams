using RuTeams.Domain.Common;

namespace RuTeams.Domain.Entities;

public sealed class Channel : Entity
{
    private Channel() { }

    public Guid TeamId { get; private set; }
    public string Name { get; private set; } = "";
    public string NameNormalized { get; private set; } = "";
    public DateTime CreatedAtUtc { get; private set; }

    public Team Team { get; private set; } = null!;
    public ICollection<Post> Posts { get; private set; } = [];
    public ICollection<Assignment> Assignments { get; private set; } = [];

    public static Channel Create(Guid teamId, string name, DateTime utcNow)
    {
        var trimmed = name.Trim();

        return new Channel
        {
            TeamId = teamId,
            Name = trimmed,
            NameNormalized = trimmed.ToLowerInvariant(),
            CreatedAtUtc = utcNow
        };
    }

    public void Rename(string name)
    {
        var trimmed = name.Trim();
        Name = trimmed;
        NameNormalized = trimmed.ToLowerInvariant();
    }
}