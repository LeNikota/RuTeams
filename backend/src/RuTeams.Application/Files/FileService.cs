using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Abstractions;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Security;
using RuTeams.Domain.Entities;

namespace RuTeams.Application.Files;

public sealed class FileService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    IFileStorage fileStorage,
    ITeamAccessService access,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IFileService
{
    public async Task<Result<FileDto>> UploadAsync(Stream content, string originalName, string contentType, long sizeBytes, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<FileDto>(Errors.Unauthorized());

        if (sizeBytes > FileRules.MaxFileSizeBytes)
            return Result.Failure<FileDto>(Errors.FileTooLarge());

        var name = Path.GetFileName(originalName);

        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure<FileDto>(Error.Validation("file", "A file is required."));

        if (name.Length > 255)
            return Result.Failure<FileDto>(Error.Validation("file", "'File name' must be 255 characters or fewer."));

        if (!FileRules.IsAllowed(name))
            return Result.Failure<FileDto>(Errors.FileTypeNotAllowed());

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var storageName = $"{Guid.NewGuid():N}{Path.GetExtension(name).ToLowerInvariant()}";
        var relativePath = $"{utcNow:yyyy}/{utcNow:MM}/{storageName}";
        var resolvedContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType;

        await fileStorage.SaveAsync(content, relativePath, ct);

        var file = StoredFile.Create(name, storageName, relativePath, resolvedContentType, sizeBytes, userId, utcNow);
        db.StoredFiles.Add(file);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(ToDto(file));
    }

    public async Task<Result<FileDownload>> OpenAsync(Guid fileId, CancellationToken ct)
    {
        var file = await db.StoredFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fileId, ct);

        if (file is null)
            return Result.Failure<FileDownload>(Errors.FileNotFound());

        if (!await CanAccessAsync(file, ct))
            return Result.Failure<FileDownload>(Errors.Forbidden());

        var stream = await fileStorage.OpenReadAsync(file.RelativePath, ct);

        if (stream is null)
            return Result.Failure<FileDownload>(Errors.FileNotFound());

        return Result.Success(new FileDownload(stream, file.ContentType, file.OriginalName));
    }

    public async Task<Result<FileDto>> GetMetadataAsync(Guid fileId, CancellationToken ct)
    {
        var file = await db.StoredFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fileId, ct);

        if (file is null)
            return Result.Failure<FileDto>(Errors.FileNotFound());

        return await CanAccessAsync(file, ct)
            ? Result.Success(ToDto(file))
            : Result.Failure<FileDto>(Errors.Forbidden());
    }

    public async Task<Result<PagedResult<FileDto>>> ListMineAsync(int page, int pageSize, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<PagedResult<FileDto>>(Errors.Unauthorized());

        var rows = await db.StoredFiles.AsNoTracking()
            .Where(f => f.UploadedByUserId == userId)
            .OrderByDescending(f => f.CreatedAtUtc)
            .Select(f => new FileDto(f.Id, f.OriginalName, f.ContentType, f.SizeBytes, f.UploadedByUserId, f.PostId != null || f.AssignmentId != null || f.CommentId != null || f.SubmissionId != null, f.CreatedAtUtc))
            .ToPagedResultAsync(page, pageSize, ct);

        return Result.Success(rows);
    }

    private async Task<bool> CanAccessAsync(StoredFile file, CancellationToken ct)
    {
        if (currentUser.IsAdmin)
            return true;

        if (!file.IsAttached)
            return file.UploadedByUserId == currentUser.UserId;

        var teamId = await ResolveTeamIdAsync(file, ct);

        return teamId is { } id && await access.IsMemberAsync(id, ct);
    }

    private async Task<Guid?> ResolveTeamIdAsync(StoredFile file, CancellationToken ct)
    {
        if (file.PostId is { } postId)
            return await db.Posts.AsNoTracking()
                .Where(p => p.Id == postId)
                .Select(p => (Guid?)p.Channel.TeamId)
                .FirstOrDefaultAsync(ct);

        if (file.AssignmentId is { } assignmentId)
            return await db.Assignments.AsNoTracking()
                .Where(a => a.Id == assignmentId)
                .Select(a => (Guid?)a.Channel.TeamId)
                .FirstOrDefaultAsync(ct);

        if (file.CommentId is { } commentId)
            return await access.GetCommentTeamIdAsync(commentId, ct);

        if (file.SubmissionId is { } submissionId)
            return await db.AssignmentSubmissions.AsNoTracking()
                .Where(s => s.Id == submissionId)
                .Select(s => (Guid?)s.Assignment.Channel.TeamId)
                .FirstOrDefaultAsync(ct);

        return null;
    }

    private static FileDto ToDto(StoredFile file) =>
        new(file.Id, file.OriginalName, file.ContentType, file.SizeBytes, file.UploadedByUserId, file.IsAttached, file.CreatedAtUtc);
}