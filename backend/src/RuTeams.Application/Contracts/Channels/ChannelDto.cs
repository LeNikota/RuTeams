namespace RuTeams.Application.Contracts.Channels;

public sealed record ChannelDto(Guid Id, Guid TeamId, string Name, DateTime CreatedAtUtc);