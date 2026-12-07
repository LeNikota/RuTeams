using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Posts;

namespace RuTeams.Application.Services.Posts;

public interface IPostService
{
    Task<Result<PostDto>> CreateAsync(Guid channelId, CreatePostRequest request, CancellationToken ct);
    Task<Result<PagedResult<PostDto>>> ListAsync(Guid channelId, int page, int pageSize, CancellationToken ct);
    Task<Result<PostDto>> GetAsync(Guid postId, CancellationToken ct);
    Task<Result<PostDto>> UpdateAsync(Guid postId, UpdatePostRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid postId, CancellationToken ct);
}
