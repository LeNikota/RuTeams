namespace RuTeams.Application.Contracts.Files;

public sealed record FileDto(Guid Id, string OriginalName, string ContentType, long SizeBytes, Guid UploadedByUserId, bool IsAttached, DateTime CreatedAtUtc);