using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Posts;
using RuTeams.Application.Contracts.Users;
using RuTeams.Application.Files;
using RuTeams.Application.Security;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Services.Posts;

public sealed class PostService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    ITeamAccessService access,
    IFileAttachmentService attachments,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IPostService
{
    private static readonly Expression<Func<Post, PostDto>> ToDto = p => new PostDto(
        p.Id,
        p.ChannelId,
        new UserSummaryDto(p.Author.Id, p.Author.DisplayName, p.Author.Email),
        p.Title,
        p.Content,
        p.Files
            .OrderBy(f => f.CreatedAtUtc)
            .Select(f => new FileDto(f.Id, f.OriginalName, f.ContentType, f.SizeBytes, f.UploadedByUserId, true, f.CreatedAtUtc))
            .ToList(),
        p.Comments.Count,
        p.CreatedAtUtc,
        p.UpdatedAtUtc);

    public async Task<Result<PostDto>> CreateAsync(Guid channelId, CreatePostRequest request, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<PostDto>(Errors.Unauthorized());

        var teamId = await access.GetChannelTeamIdAsync(channelId, ct);

        if (teamId is null)
            return Result.Failure<PostDto>(Errors.ChannelNotFound());

        if (!await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<PostDto>(Errors.NotTeamMember());

        var post = Post.Create(channelId, userId, request.Title, request.Content, timeProvider.GetUtcNow().UtcDateTime);

        var attached = await attachments.AttachAsync(FileOwnerType.Post, post.Id, request.FileIds ?? [], ct);

        if (attached.IsFailure)
            return Result.Failure<PostDto>(attached.Error!);

        db.Posts.Add(post);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(post.Id, ct))!);
    }

    public async Task<Result<PagedResult<PostDto>>> ListAsync(Guid channelId, int page, int pageSize, CancellationToken ct)
    {
        var teamId = await access.GetChannelTeamIdAsync(channelId, ct);

        if (teamId is null)
            return Result.Failure<PagedResult<PostDto>>(Errors.ChannelNotFound());

        if (!await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<PagedResult<PostDto>>(Errors.NotTeamMember());

        var rows = await db.Posts.AsNoTracking()
            .Where(p => p.ChannelId == channelId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ThenByDescending(p => p.Id)
            .Select(ToDto)
            .ToPagedResultAsync(page, pageSize, ct);

        return Result.Success(rows);
    }

    public async Task<Result<PostDto>> GetAsync(Guid postId, CancellationToken ct)
    {
        var post = await FindAsync(postId, ct);

        if (post is null)
            return Result.Failure<PostDto>(Errors.PostNotFound());

        var teamId = await access.GetChannelTeamIdAsync(post.ChannelId, ct);

        if (teamId is null || !await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<PostDto>(Errors.NotTeamMember());

        return Result.Success(post);
    }

    public async Task<Result<PostDto>> UpdateAsync(Guid postId, UpdatePostRequest request, CancellationToken ct)
    {
        var post = await db.Posts.FirstOrDefaultAsync(p => p.Id == postId, ct);

        if (post is null)
            return Result.Failure<PostDto>(Errors.PostNotFound());

        if (!await CanModifyAsync(post, ct))
            return Result.Failure<PostDto>(Errors.Forbidden());

        if (request.FileIds is { Count: > 0 } fileIds)
        {
            var replaced = await attachments.ReplaceAsync(FileOwnerType.Post, post.Id, fileIds, ct);

            if (replaced.IsFailure)
                return Result.Failure<PostDto>(replaced.Error!);
        }

        post.Update(request.Title, request.Content, timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(post.Id, ct))!);
    }

    public async Task<Result> DeleteAsync(Guid postId, CancellationToken ct)
    {
        var post = await db.Posts.FirstOrDefaultAsync(p => p.Id == postId, ct);

        if (post is null)
            return Result.Failure(Errors.PostNotFound());

        if (!await CanModifyAsync(post, ct))
            return Result.Failure(Errors.Forbidden());

        var files = await db.StoredFiles
            .Where(f => f.PostId == postId || (f.Comment != null && f.Comment.PostId == postId))
            .ToListAsync(ct);

        db.Posts.Remove(post);
        await unitOfWork.SaveChangesAsync(ct);
        await attachments.DeletePhysicalAsync(files, ct);

        return Result.Success();
    }

    private Task<PostDto?> FindAsync(Guid postId, CancellationToken ct) =>
        db.Posts.AsNoTracking()
            .Where(p => p.Id == postId)
            .Select(ToDto)
            .FirstOrDefaultAsync(ct);

    private async Task<bool> CanModifyAsync(Post post, CancellationToken ct)
    {
        if (post.AuthorId == currentUser.UserId)
            return true;

        var teamId = await access.GetChannelTeamIdAsync(post.ChannelId, ct);

        return teamId is { } id && await access.IsOwnerAsync(id, ct);
    }
}
