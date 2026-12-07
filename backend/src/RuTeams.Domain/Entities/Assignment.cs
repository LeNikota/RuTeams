using RuTeams.Domain.Common;

namespace RuTeams.Domain.Entities;

public sealed class Assignment : Entity
{
    private Assignment() { }

    public Guid ChannelId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public DateTime? DeadlineUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public Channel Channel { get; private set; } = null!;
    public User Author { get; private set; } = null!;
    public ICollection<Comment> Comments { get; private set; } = [];
    public ICollection<AssignmentSubmission> Submissions { get; private set; } = [];
    public ICollection<StoredFile> Files { get; private set; } = [];

    public static Assignment Create(Guid channelId, Guid authorId, string title, string description, DateTime? deadlineUtc, DateTime utcNow) =>
        new()
        {
            ChannelId = channelId,
            AuthorId = authorId,
            Title = title.Trim(),
            Description = description,
            DeadlineUtc = deadlineUtc,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };

    public void Update(string title, string description, DateTime? deadlineUtc, DateTime utcNow)
    {
        Title = title.Trim();
        Description = description;
        DeadlineUtc = deadlineUtc;
        UpdatedAtUtc = utcNow;
    }
}