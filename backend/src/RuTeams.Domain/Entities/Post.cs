using RuTeams.Domain.Common;

namespace RuTeams.Domain.Entities;

public sealed class Post : Entity
{
    private Post() { }

    public Guid ChannelId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Title { get; private set; } = "";
    public string Content { get; private set; } = "";
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public Channel Channel { get; private set; } = null!;
    public User Author { get; private set; } = null!;
    public ICollection<Comment> Comments { get; private set; } = [];
    public ICollection<StoredFile> Files { get; private set; } = [];

    public static Post Create(Guid channelId, Guid authorId, string title, string content, DateTime utcNow) =>
        new()
        {
            ChannelId = channelId,
            AuthorId = authorId,
            Title = title.Trim(),
            Content = content,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };

    public void Update(string title, string content, DateTime utcNow)
    {
        Title = title.Trim();
        Content = content;
        UpdatedAtUtc = utcNow;
    }
}