using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Channels;

namespace RuTeams.Application.Services.Channels;

public interface IChannelService
{
    Task<Result<ChannelDto>> CreateAsync(Guid teamId, CreateChannelRequest request, CancellationToken ct);
    Task<Result<PagedResult<ChannelDto>>> ListAsync(Guid teamId, int page, int pageSize, CancellationToken ct);
    Task<Result<ChannelDto>> GetAsync(Guid channelId, CancellationToken ct);
    Task<Result<ChannelDto>> UpdateAsync(Guid channelId, UpdateChannelRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid channelId, CancellationToken ct);
}
