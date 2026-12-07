using RuTeams.Domain.Common;
using RuTeams.Domain.Enums;

namespace RuTeams.Domain.Entities;

public sealed class StoredFile : Entity
{
    private StoredFile() { }

    public string OriginalName { get; private set; } = "";
    public string StorageName { get; private set; } = "";
    public string RelativePath { get; private set; } = "";
    public string ContentType { get; private set; } = "";
    public long SizeBytes { get; private set; }
    public Guid UploadedByUserId { get; private set; }
    public Guid? PostId { get; private set; }
    public Guid? AssignmentId { get; private set; }
    public Guid? CommentId { get; private set; }
    public Guid? SubmissionId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public User UploadedBy { get; private set; } = null!;
    public Post? Post { get; private set; }
    public Assignment? Assignment { get; private set; }
    public Comment? Comment { get; private set; }
    public AssignmentSubmission? Submission { get; private set; }

    public bool IsAttached => PostId is not null || AssignmentId is not null || CommentId is not null || SubmissionId is not null;

    public static StoredFile Create(string originalName, string storageName, string relativePath, string contentType, long sizeBytes, Guid uploadedByUserId, DateTime utcNow) =>
        new()
        {
            OriginalName = originalName,
            StorageName = storageName,
            RelativePath = relativePath,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            UploadedByUserId = uploadedByUserId,
            CreatedAtUtc = utcNow
        };

    public void AttachTo(FileOwnerType ownerType, Guid ownerId)
    {
        if (IsAttached)
            throw new InvalidOperationException("The file is already attached.");

        switch (ownerType)
        {
            case FileOwnerType.Post:
                PostId = ownerId;
                break;
            case FileOwnerType.Assignment:
                AssignmentId = ownerId;
                break;
            case FileOwnerType.Comment:
                CommentId = ownerId;
                break;
            case FileOwnerType.Submission:
                SubmissionId = ownerId;
                break;
            default:
                throw new InvalidOperationException("Unknown file owner type.");
        }
    }

    public void Detach()
    {
        PostId = null;
        AssignmentId = null;
        CommentId = null;
        SubmissionId = null;
    }
}