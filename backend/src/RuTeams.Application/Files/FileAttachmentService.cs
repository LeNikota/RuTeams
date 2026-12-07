using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Abstractions;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Files;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Files;

public sealed class FileAttachmentService(
    IAppDbContext db,
    IFileStorage fileStorage,
    ICurrentUser currentUser) : IFileAttachmentService
{
    public async Task<Result> AttachAsync(FileOwnerType ownerType, Guid ownerId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct)
    {
        if (fileIds.Count == 0)
            return Result.Success();

        if (fileIds.Count > FileRules.MaxFilesPerEntity)
            return Result.Failure(Errors.TooManyAttachments());

        if (currentUser.UserId is not { } userId)
            return Result.Failure(Errors.Unauthorized());

        var files = await db.StoredFiles.Where(f => fileIds.Contains(f.Id)).ToListAsync(ct);

        if (files.Count != fileIds.Count)
            return Result.Failure(Errors.InvalidFileIds());

        if (files.Any(f => f.UploadedByUserId != userId))
            return Result.Failure(Errors.FileNotOwned());

        if (files.Any(f => f.IsAttached))
            return Result.Failure(Errors.FileAlreadyAttached());

        foreach (var file in files)
            file.AttachTo(ownerType, ownerId);

        return Result.Success();
    }

    public async Task<Result> ReplaceAsync(FileOwnerType ownerType, Guid ownerId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct)
    {
        if (fileIds.Count == 0)
            return Result.Success();

        if (fileIds.Count > FileRules.MaxFilesPerEntity)
            return Result.Failure(Errors.TooManyAttachments());

        if (currentUser.UserId is not { } userId)
            return Result.Failure(Errors.Unauthorized());

        var requested = await db.StoredFiles.Where(f => fileIds.Contains(f.Id)).ToListAsync(ct);

        if (requested.Count != fileIds.Count)
            return Result.Failure(Errors.InvalidFileIds());

        if (requested.Any(f => f.UploadedByUserId != userId))
            return Result.Failure(Errors.FileNotOwned());

        if (requested.Any(f => f.IsAttached && !IsOwnedBy(f, ownerType, ownerId)))
            return Result.Failure(Errors.FileAlreadyAttached());

        var existing = await OwnedBy(ownerType, ownerId).ToListAsync(ct);

        foreach (var file in existing.Where(f => !fileIds.Contains(f.Id)))
            file.Detach();

        foreach (var file in requested.Where(f => !f.IsAttached))
            file.AttachTo(ownerType, ownerId);

        return Result.Success();
    }

    public async Task<IReadOnlyList<FileDto>> ListAsync(FileOwnerType ownerType, Guid ownerId, CancellationToken ct) =>
        await OwnedBy(ownerType, ownerId)
            .AsNoTracking()
            .OrderBy(f => f.CreatedAtUtc)
            .Select(f => new FileDto(f.Id, f.OriginalName, f.ContentType, f.SizeBytes, f.UploadedByUserId, true, f.CreatedAtUtc))
            .ToListAsync(ct);

    public async Task DeletePhysicalAsync(IEnumerable<StoredFile> files, CancellationToken ct)
    {
        foreach (var file in files)
        {
            try
            {
                await fileStorage.DeleteAsync(file.RelativePath, ct);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    private IQueryable<StoredFile> OwnedBy(FileOwnerType ownerType, Guid ownerId) => ownerType switch
    {
        FileOwnerType.Post => db.StoredFiles.Where(f => f.PostId == ownerId),
        FileOwnerType.Assignment => db.StoredFiles.Where(f => f.AssignmentId == ownerId),
        FileOwnerType.Comment => db.StoredFiles.Where(f => f.CommentId == ownerId),
        FileOwnerType.Submission => db.StoredFiles.Where(f => f.SubmissionId == ownerId),
        _ => db.StoredFiles.Where(f => false)
    };

    private static bool IsOwnedBy(StoredFile file, FileOwnerType ownerType, Guid ownerId) => ownerType switch
    {
        FileOwnerType.Post => file.PostId == ownerId,
        FileOwnerType.Assignment => file.AssignmentId == ownerId,
        FileOwnerType.Comment => file.CommentId == ownerId,
        FileOwnerType.Submission => file.SubmissionId == ownerId,
        _ => false
    };
}