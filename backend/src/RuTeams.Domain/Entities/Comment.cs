using RuTeams.Domain.Common;

namespace RuTeams.Domain.Entities;

public sealed class Comment : Entity
{
    private Comment() { }

    public Guid AuthorId { get; private set; }
    public string Content { get; private set; } = "";
    public Guid? PostId { get; private set; }
    public Guid? AssignmentId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public User Author { get; private set; } = null!;
    public Post? Post { get; private set; }
    public Assignment? Assignment { get; private set; }
    public ICollection<StoredFile> Files { get; private set; } = [];

    public static Comment CreateForPost(Guid postId, Guid authorId, string content, DateTime utcNow) =>
        new()
        {
            PostId = postId,
            AuthorId = authorId,
            Content = content,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };

    public static Comment CreateForAssignment(Guid assignmentId, Guid authorId, string content, DateTime utcNow) =>
        new()
        {
            AssignmentId = assignmentId,
            AuthorId = authorId,
            Content = content,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };

    public void Update(string content, DateTime utcNow)
    {
        Content = content;
        UpdatedAtUtc = utcNow;
    }
}