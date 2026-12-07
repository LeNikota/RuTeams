using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Comments;

namespace RuTeams.Application.Services.Comments;

public interface ICommentService
{
    Task<Result<CommentDto>> CreateForPostAsync(Guid postId, CreateCommentRequest request, CancellationToken ct);
    Task<Result<CommentDto>> CreateForAssignmentAsync(Guid assignmentId, CreateCommentRequest request, CancellationToken ct);
    Task<Result<PagedResult<CommentDto>>> ListForPostAsync(Guid postId, int page, int pageSize, CancellationToken ct);
    Task<Result<PagedResult<CommentDto>>> ListForAssignmentAsync(Guid assignmentId, int page, int pageSize, CancellationToken ct);
    Task<Result<CommentDto>> UpdateAsync(Guid commentId, UpdateCommentRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid commentId, CancellationToken ct);
}