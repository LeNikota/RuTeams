using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Teams;
using RuTeams.Application.Services.Teams;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api/teams")]
[Authorize]
public sealed class TeamsController(ITeamService teamService) : ControllerBase
{
    [HttpPost]
    [ValidationFilter<CreateTeamRequest>]
    public async Task<IActionResult> Create(CreateTeamRequest request, CancellationToken ct)
    {
        var result = await teamService.CreateAsync(request, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { teamId = result.Value.Id }, result.Value)
            : this.ToActionResult(result);
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        CancellationToken ct = default)
    {
        var result = await teamService.ListAsync(page, pageSize, ct);

        return this.ToActionResult(result);
    }

    [HttpGet("{teamId:guid}")]
    public async Task<IActionResult> Get(Guid teamId, CancellationToken ct)
    {
        var result = await teamService.GetAsync(teamId, ct);

        return this.ToActionResult(result);
    }

    [HttpPut("{teamId:guid}")]
    [ValidationFilter<UpdateTeamRequest>]
    public async Task<IActionResult> Update(Guid teamId, UpdateTeamRequest request, CancellationToken ct)
    {
        var result = await teamService.UpdateAsync(teamId, request, ct);

        return this.ToActionResult(result);
    }

    [HttpDelete("{teamId:guid}")]
    public async Task<IActionResult> Delete(Guid teamId, CancellationToken ct)
    {
        var result = await teamService.DeleteAsync(teamId, ct);

        return this.ToActionResult(result);
    }

    [HttpPost("join")]
    [ValidationFilter<JoinTeamRequest>]
    public async Task<IActionResult> Join(JoinTeamRequest request, CancellationToken ct)
    {
        var result = await teamService.JoinByCodeAsync(request, ct);

        return this.ToActionResult(result);
    }

    [HttpPost("{teamId:guid}/invite-code/regenerate")]
    public async Task<IActionResult> RegenerateInviteCode(Guid teamId, CancellationToken ct)
    {
        var result = await teamService.RegenerateInviteCodeAsync(teamId, ct);

        return this.ToActionResult(result);
    }
}
