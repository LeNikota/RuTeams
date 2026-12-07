using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Posts;
using RuTeams.Application.Services.Posts;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class PostsController(IPostService postService) : ControllerBase
{
    [HttpPost("channels/{channelId:guid}/posts")]
    [ValidationFilter<CreatePostRequest>]
    public async Task<IActionResult> Create(Guid channelId, CreatePostRequest request, CancellationToken ct)
    {
        var result = await postService.CreateAsync(channelId, request, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { postId = result.Value.Id }, result.Value)
            : this.ToActionResult(result);
    }

    [HttpGet("channels/{channelId:guid}/posts")]
    public async Task<IActionResult> List(
        Guid channelId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        CancellationToken ct = default)
    {
        var result = await postService.ListAsync(channelId, page, pageSize, ct);

        return this.ToActionResult(result);
    }

    [HttpGet("posts/{postId:guid}")]
    public async Task<IActionResult> Get(Guid postId, CancellationToken ct)
    {
        var result = await postService.GetAsync(postId, ct);

        return this.ToActionResult(result);
    }

    [HttpPut("posts/{postId:guid}")]
    [ValidationFilter<UpdatePostRequest>]
    public async Task<IActionResult> Update(Guid postId, UpdatePostRequest request, CancellationToken ct)
    {
        var result = await postService.UpdateAsync(postId, request, ct);

        return this.ToActionResult(result);
    }

    [HttpDelete("posts/{postId:guid}")]
    public async Task<IActionResult> Delete(Guid postId, CancellationToken ct)
    {
        var result = await postService.DeleteAsync(postId, ct);

        return this.ToActionResult(result);
    }
}
