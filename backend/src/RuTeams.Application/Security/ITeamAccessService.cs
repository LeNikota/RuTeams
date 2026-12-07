namespace RuTeams.Application.Security;

public interface ITeamAccessService
{
    Task<bool> IsMemberAsync(Guid teamId, CancellationToken ct);
    Task<bool> IsOwnerAsync(Guid teamId, CancellationToken ct);
    Task<Guid?> GetChannelTeamIdAsync(Guid channelId, CancellationToken ct);
    Task<Guid?> GetPostTeamIdAsync(Guid postId, CancellationToken ct);
    Task<Guid?> GetAssignmentTeamIdAsync(Guid assignmentId, CancellationToken ct);
    Task<Guid?> GetCommentTeamIdAsync(Guid commentId, CancellationToken ct);
}