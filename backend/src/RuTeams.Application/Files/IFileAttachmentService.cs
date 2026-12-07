using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Files;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Files;

public interface IFileAttachmentService
{
    Task<Result> AttachAsync(FileOwnerType ownerType, Guid ownerId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct);
    Task<Result> ReplaceAsync(FileOwnerType ownerType, Guid ownerId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct);
    Task<IReadOnlyList<FileDto>> ListAsync(FileOwnerType ownerType, Guid ownerId, CancellationToken ct);
    Task DeletePhysicalAsync(IEnumerable<StoredFile> files, CancellationToken ct);
}