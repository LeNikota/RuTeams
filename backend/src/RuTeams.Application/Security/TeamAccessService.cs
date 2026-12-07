using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Common;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Security;

public sealed class TeamAccessService(IAppDbContext db, ICurrentUser currentUser) : ITeamAccessService
{
    public async Task<bool> IsMemberAsync(Guid teamId, CancellationToken ct)
    {
        if (currentUser.IsAdmin)
            return true;

        if (currentUser.UserId is not { } userId)
            return false;

        return await db.TeamMembers.AsNoTracking()
            .AnyAsync(m => m.TeamId == teamId && m.UserId == userId, ct);
    }

    public async Task<bool> IsOwnerAsync(Guid teamId, CancellationToken ct)
    {
        if (currentUser.IsAdmin)
            return true;

        if (currentUser.UserId is not { } userId)
            return false;

        return await db.TeamMembers.AsNoTracking()
            .AnyAsync(m => m.TeamId == teamId && m.UserId == userId && m.Role == TeamRole.Owner, ct);
    }

    public Task<Guid?> GetChannelTeamIdAsync(Guid channelId, CancellationToken ct) =>
        db.Channels.AsNoTracking()
            .Where(c => c.Id == channelId)
            .Select(c => (Guid?)c.TeamId)
            .FirstOrDefaultAsync(ct);

    public Task<Guid?> GetPostTeamIdAsync(Guid postId, CancellationToken ct) =>
        db.Posts.AsNoTracking()
            .Where(p => p.Id == postId)
            .Select(p => (Guid?)p.Channel.TeamId)
            .FirstOrDefaultAsync(ct);

    public Task<Guid?> GetAssignmentTeamIdAsync(Guid assignmentId, CancellationToken ct) =>
        db.Assignments.AsNoTracking()
            .Where(a => a.Id == assignmentId)
            .Select(a => (Guid?)a.Channel.TeamId)
            .FirstOrDefaultAsync(ct);

    public Task<Guid?> GetCommentTeamIdAsync(Guid commentId, CancellationToken ct) =>
        db.Comments.AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(c => (Guid?)(c.PostId != null ? c.Post!.Channel.TeamId : c.Assignment!.Channel.TeamId))
            .FirstOrDefaultAsync(ct);
}