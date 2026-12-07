using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Comments;
using RuTeams.Application.Services.Comments;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class CommentsController(ICommentService commentService) : ControllerBase
{
    [HttpPost("posts/{postId:guid}/comments")]
    [ValidationFilter<CreateCommentRequest>]
    public async Task<IActionResult> CreateForPost(Guid postId, CreateCommentRequest request, CancellationToken ct)
    {
        var result = await commentService.CreateForPostAsync(postId, request, ct);

        return result.IsSuccess
            ? Created($"/api/comments/{result.Value.Id}", result.Value)
            : this.ToActionResult(result);
    }

    [HttpGet("posts/{postId:guid}/comments")]
    public async Task<IActionResult> ListForPost(
        Guid postId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        CancellationToken ct = default)
    {
        var result = await commentService.ListForPostAsync(postId, page, pageSize, ct);

        return this.ToActionResult(result);
    }

    [HttpPost("assignments/{assignmentId:guid}/comments")]
    [ValidationFilter<CreateCommentRequest>]
    public async Task<IActionResult> CreateForAssignment(Guid assignmentId, CreateCommentRequest request, CancellationToken ct)
    {
        var result = await commentService.CreateForAssignmentAsync(assignmentId, request, ct);

        return result.IsSuccess
            ? Created($"/api/comments/{result.Value.Id}", result.Value)
            : this.ToActionResult(result);
    }

    [HttpGet("assignments/{assignmentId:guid}/comments")]
    public async Task<IActionResult> ListForAssignment(
        Guid assignmentId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        CancellationToken ct = default)
    {
        var result = await commentService.ListForAssignmentAsync(assignmentId, page, pageSize, ct);

        return this.ToActionResult(result);
    }

    [HttpPut("comments/{commentId:guid}")]
    [ValidationFilter<UpdateCommentRequest>]
    public async Task<IActionResult> Update(Guid commentId, UpdateCommentRequest request, CancellationToken ct)
    {
        var result = await commentService.UpdateAsync(commentId, request, ct);

        return this.ToActionResult(result);
    }

    [HttpDelete("comments/{commentId:guid}")]
    public async Task<IActionResult> Delete(Guid commentId, CancellationToken ct)
    {
        var result = await commentService.DeleteAsync(commentId, ct);

        return this.ToActionResult(result);
    }
}