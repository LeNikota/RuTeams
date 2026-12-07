using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Channels;
using RuTeams.Application.Services.Channels;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class ChannelsController(IChannelService channelService) : ControllerBase
{
    [HttpPost("teams/{teamId:guid}/channels")]
    [ValidationFilter<CreateChannelRequest>]
    public async Task<IActionResult> Create(Guid teamId, CreateChannelRequest request, CancellationToken ct)
    {
        var result = await channelService.CreateAsync(teamId, request, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { channelId = result.Value.Id }, result.Value)
            : this.ToActionResult(result);
    }

    [HttpGet("teams/{teamId:guid}/channels")]
    public async Task<IActionResult> List(
        Guid teamId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        CancellationToken ct = default)
    {
        var result = await channelService.ListAsync(teamId, page, pageSize, ct);

        return this.ToActionResult(result);
    }

    [HttpGet("channels/{channelId:guid}")]
    public async Task<IActionResult> Get(Guid channelId, CancellationToken ct)
    {
        var result = await channelService.GetAsync(channelId, ct);

        return this.ToActionResult(result);
    }

    [HttpPut("channels/{channelId:guid}")]
    [ValidationFilter<UpdateChannelRequest>]
    public async Task<IActionResult> Update(Guid channelId, UpdateChannelRequest request, CancellationToken ct)
    {
        var result = await channelService.UpdateAsync(channelId, request, ct);

        return this.ToActionResult(result);
    }

    [HttpDelete("channels/{channelId:guid}")]
    public async Task<IActionResult> Delete(Guid channelId, CancellationToken ct)
    {
        var result = await channelService.DeleteAsync(channelId, ct);

        return this.ToActionResult(result);
    }
}
