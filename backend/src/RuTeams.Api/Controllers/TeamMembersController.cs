using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Teams;
using RuTeams.Application.Services.Teams;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api/teams/{teamId:guid}")]
[Authorize]
public sealed class TeamMembersController(ITeamService teamService) : ControllerBase
{
    [HttpGet("members")]
    public async Task<IActionResult> List(
        Guid teamId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        CancellationToken ct = default)
    {
        var result = await teamService.ListMembersAsync(teamId, page, pageSize, ct);

        return this.ToActionResult(result);
    }

    [HttpPost("members")]
    [ValidationFilter<AddMemberRequest>]
    public async Task<IActionResult> Add(Guid teamId, AddMemberRequest request, CancellationToken ct)
    {
        var result = await teamService.AddMemberAsync(teamId, request, ct);

        return result.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, result.Value)
            : this.ToActionResult(result);
    }

    [HttpDelete("members/{userId:guid}")]
    public async Task<IActionResult> Remove(Guid teamId, Guid userId, CancellationToken ct)
    {
        var result = await teamService.RemoveMemberAsync(teamId, userId, ct);

        return this.ToActionResult(result);
    }

    [HttpPost("transfer-ownership")]
    [ValidationFilter<TransferOwnershipRequest>]
    public async Task<IActionResult> TransferOwnership(Guid teamId, TransferOwnershipRequest request, CancellationToken ct)
    {
        var result = await teamService.TransferOwnershipAsync(teamId, request, ct);

        return this.ToActionResult(result);
    }
}