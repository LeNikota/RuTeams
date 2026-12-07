using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Assignments;
using RuTeams.Application.Services.Assignments;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class AssignmentsController(IAssignmentService assignmentService) : ControllerBase
{
    [HttpPost("channels/{channelId:guid}/assignments")]
    [ValidationFilter<CreateAssignmentRequest>]
    public async Task<IActionResult> Create(Guid channelId, CreateAssignmentRequest request, CancellationToken ct)
    {
        var result = await assignmentService.CreateAsync(channelId, request, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { assignmentId = result.Value.Id }, result.Value)
            : this.ToActionResult(result);
    }

    [HttpGet("channels/{channelId:guid}/assignments")]
    public async Task<IActionResult> List(
        Guid channelId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        CancellationToken ct = default)
    {
        var result = await assignmentService.ListAsync(channelId, page, pageSize, ct);

        return this.ToActionResult(result);
    }

    [HttpGet("assignments/{assignmentId:guid}")]
    public async Task<IActionResult> Get(Guid assignmentId, CancellationToken ct)
    {
        var result = await assignmentService.GetAsync(assignmentId, ct);

        return this.ToActionResult(result);
    }

    [HttpPut("assignments/{assignmentId:guid}")]
    [ValidationFilter<UpdateAssignmentRequest>]
    public async Task<IActionResult> Update(Guid assignmentId, UpdateAssignmentRequest request, CancellationToken ct)
    {
        var result = await assignmentService.UpdateAsync(assignmentId, request, ct);

        return this.ToActionResult(result);
    }

    [HttpDelete("assignments/{assignmentId:guid}")]
    public async Task<IActionResult> Delete(Guid assignmentId, CancellationToken ct)
    {
        var result = await assignmentService.DeleteAsync(assignmentId, ct);

        return this.ToActionResult(result);
    }
}
