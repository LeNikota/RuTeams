using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Abstractions;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Channels;
using RuTeams.Application.Security;
using RuTeams.Domain.Entities;

namespace RuTeams.Application.Services.Channels;

public sealed class ChannelService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    ITeamAccessService access,
    IFileStorage fileStorage,
    TimeProvider timeProvider) : IChannelService
{
    public async Task<Result<ChannelDto>> CreateAsync(Guid teamId, CreateChannelRequest request, CancellationToken ct)
    {
        if (!await db.Teams.AnyAsync(t => t.Id == teamId, ct))
            return Result.Failure<ChannelDto>(Errors.TeamNotFound());

        if (!await access.IsOwnerAsync(teamId, ct))
            return Result.Failure<ChannelDto>(Errors.NotTeamOwner());

        var channel = Channel.Create(teamId, request.Name, timeProvider.GetUtcNow().UtcDateTime);

        if (await db.Channels.AnyAsync(c => c.TeamId == teamId && c.NameNormalized == channel.NameNormalized, ct))
            return Result.Failure<ChannelDto>(Errors.ChannelNameTaken());

        db.Channels.Add(channel);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(ToDto(channel));
    }

    public async Task<Result<PagedResult<ChannelDto>>> ListAsync(Guid teamId, int page, int pageSize, CancellationToken ct)
    {
        if (!await db.Teams.AnyAsync(t => t.Id == teamId, ct))
            return Result.Failure<PagedResult<ChannelDto>>(Errors.TeamNotFound());

        if (!await access.IsMemberAsync(teamId, ct))
            return Result.Failure<PagedResult<ChannelDto>>(Errors.NotTeamMember());

        var rows = await db.Channels.AsNoTracking()
            .Where(c => c.TeamId == teamId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new ChannelDto(c.Id, c.TeamId, c.Name, c.CreatedAtUtc))
            .ToPagedResultAsync(page, pageSize, ct);

        return Result.Success(rows);
    }

    public async Task<Result<ChannelDto>> GetAsync(Guid channelId, CancellationToken ct)
    {
        var channel = await db.Channels.AsNoTracking().FirstOrDefaultAsync(c => c.Id == channelId, ct);

        if (channel is null)
            return Result.Failure<ChannelDto>(Errors.ChannelNotFound());

        if (!await access.IsMemberAsync(channel.TeamId, ct))
            return Result.Failure<ChannelDto>(Errors.NotTeamMember());

        return Result.Success(ToDto(channel));
    }

    public async Task<Result<ChannelDto>> UpdateAsync(Guid channelId, UpdateChannelRequest request, CancellationToken ct)
    {
        var channel = await db.Channels.FirstOrDefaultAsync(c => c.Id == channelId, ct);

        if (channel is null)
            return Result.Failure<ChannelDto>(Errors.ChannelNotFound());

        if (!await access.IsOwnerAsync(channel.TeamId, ct))
            return Result.Failure<ChannelDto>(Errors.NotTeamOwner());

        var normalized = request.Name.Trim().ToLowerInvariant();

        if (await db.Channels.AnyAsync(c => c.TeamId == channel.TeamId && c.Id != channelId && c.NameNormalized == normalized, ct))
            return Result.Failure<ChannelDto>(Errors.ChannelNameTaken());

        channel.Rename(request.Name);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(ToDto(channel));
    }

    public async Task<Result> DeleteAsync(Guid channelId, CancellationToken ct)
    {
        var channel = await db.Channels.FirstOrDefaultAsync(c => c.Id == channelId, ct);

        if (channel is null)
            return Result.Failure(Errors.ChannelNotFound());

        if (!await access.IsOwnerAsync(channel.TeamId, ct))
            return Result.Failure(Errors.NotTeamOwner());

        var relativePaths = await GetChannelFilePathsAsync(channelId, ct);

        db.Channels.Remove(channel);
        await unitOfWork.SaveChangesAsync(ct);

        foreach (var relativePath in relativePaths)
        {
            try
            {
                await fileStorage.DeleteAsync(relativePath, ct);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        return Result.Success();
    }

    private Task<List<string>> GetChannelFilePathsAsync(Guid channelId, CancellationToken ct) =>
        db.StoredFiles.AsNoTracking()
            .Where(f =>
                (f.Post != null && f.Post.ChannelId == channelId)
                || (f.Assignment != null && f.Assignment.ChannelId == channelId)
                || (f.Submission != null && f.Submission.Assignment.ChannelId == channelId)
                || (f.Comment != null && (
                    (f.Comment.Post != null && f.Comment.Post.ChannelId == channelId)
                    || (f.Comment.Assignment != null && f.Comment.Assignment.ChannelId == channelId))))
            .Select(f => f.RelativePath)
            .ToListAsync(ct);

    private static ChannelDto ToDto(Channel channel) =>
        new(channel.Id, channel.TeamId, channel.Name, channel.CreatedAtUtc);
}
