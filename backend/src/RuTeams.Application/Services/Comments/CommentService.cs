using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Comments;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Users;
using RuTeams.Application.Files;
using RuTeams.Application.Security;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Services.Comments;

public sealed class CommentService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    ITeamAccessService access,
    IFileAttachmentService attachments,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommentService
{
    private static readonly Expression<Func<Comment, CommentDto>> ToDto = c => new CommentDto(
        c.Id,
        new UserSummaryDto(c.Author.Id, c.Author.DisplayName, c.Author.Email),
        c.Content,
        c.PostId,
        c.AssignmentId,
        c.Files
            .OrderBy(f => f.CreatedAtUtc)
            .Select(f => new FileDto(f.Id, f.OriginalName, f.ContentType, f.SizeBytes, f.UploadedByUserId, true, f.CreatedAtUtc))
            .ToList(),
        c.CreatedAtUtc,
        c.UpdatedAtUtc);

    public Task<Result<CommentDto>> CreateForPostAsync(Guid postId, CreateCommentRequest request, CancellationToken ct) =>
        CreateAsync(postId, request, isPost: true, ct);

    public Task<Result<CommentDto>> CreateForAssignmentAsync(Guid assignmentId, CreateCommentRequest request, CancellationToken ct) =>
        CreateAsync(assignmentId, request, isPost: false, ct);

    public async Task<Result<PagedResult<CommentDto>>> ListForPostAsync(Guid postId, int page, int pageSize, CancellationToken ct)
    {
        var teamId = await access.GetPostTeamIdAsync(postId, ct);

        if (teamId is null)
            return Result.Failure<PagedResult<CommentDto>>(Errors.PostNotFound());

        if (!await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<PagedResult<CommentDto>>(Errors.NotTeamMember());

        var rows = await db.Comments.AsNoTracking()
            .Where(c => c.PostId == postId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ThenByDescending(c => c.Id)
            .Select(ToDto)
            .ToPagedResultAsync(page, pageSize, ct);

        return Result.Success(rows);
    }

    public async Task<Result<PagedResult<CommentDto>>> ListForAssignmentAsync(Guid assignmentId, int page, int pageSize, CancellationToken ct)
    {
        var teamId = await access.GetAssignmentTeamIdAsync(assignmentId, ct);

        if (teamId is null)
            return Result.Failure<PagedResult<CommentDto>>(Errors.AssignmentNotFound());

        if (!await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<PagedResult<CommentDto>>(Errors.NotTeamMember());

        var rows = await db.Comments.AsNoTracking()
            .Where(c => c.AssignmentId == assignmentId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ThenByDescending(c => c.Id)
            .Select(ToDto)
            .ToPagedResultAsync(page, pageSize, ct);

        return Result.Success(rows);
    }

    public async Task<Result<CommentDto>> UpdateAsync(Guid commentId, UpdateCommentRequest request, CancellationToken ct)
    {
        var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == commentId, ct);

        if (comment is null)
            return Result.Failure<CommentDto>(Errors.CommentNotFound());

        if (!await CanModifyAsync(comment, ct))
            return Result.Failure<CommentDto>(Errors.Forbidden());

        comment.Update(request.Content, timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(comment.Id, ct))!);
    }

    public async Task<Result> DeleteAsync(Guid commentId, CancellationToken ct)
    {
        var comment = await db.Comments.FirstOrDefaultAsync(c => c.Id == commentId, ct);

        if (comment is null)
            return Result.Failure(Errors.CommentNotFound());

        if (!await CanModifyAsync(comment, ct))
            return Result.Failure(Errors.Forbidden());

        var files = await db.StoredFiles.Where(f => f.CommentId == commentId).ToListAsync(ct);

        db.Comments.Remove(comment);
        await unitOfWork.SaveChangesAsync(ct);
        await attachments.DeletePhysicalAsync(files, ct);

        return Result.Success();
    }

    private async Task<Result<CommentDto>> CreateAsync(Guid parentId, CreateCommentRequest request, bool isPost, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<CommentDto>(Errors.Unauthorized());

        var parentTeamId = isPost
            ? await access.GetPostTeamIdAsync(parentId, ct)
            : await access.GetAssignmentTeamIdAsync(parentId, ct);

        if (parentTeamId is null)
            return Result.Failure<CommentDto>(isPost ? Errors.PostNotFound() : Errors.AssignmentNotFound());

        if (!await access.IsMemberAsync(parentTeamId.Value, ct))
            return Result.Failure<CommentDto>(Errors.NotTeamMember());

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var comment = isPost
            ? Comment.CreateForPost(parentId, userId, request.Content, now)
            : Comment.CreateForAssignment(parentId, userId, request.Content, now);

        var attached = await attachments.AttachAsync(FileOwnerType.Comment, comment.Id, request.FileIds ?? [], ct);

        if (attached.IsFailure)
            return Result.Failure<CommentDto>(attached.Error!);

        db.Comments.Add(comment);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(comment.Id, ct))!);
    }

    private Task<CommentDto?> FindAsync(Guid commentId, CancellationToken ct) =>
        db.Comments.AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(ToDto)
            .FirstOrDefaultAsync(ct);

    private async Task<bool> CanModifyAsync(Comment comment, CancellationToken ct)
    {
        if (comment.AuthorId == currentUser.UserId)
            return true;

        var teamId = await access.GetCommentTeamIdAsync(comment.Id, ct);

        return teamId is { } id && await access.IsOwnerAsync(id, ct);
    }
}