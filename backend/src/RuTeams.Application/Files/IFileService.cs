using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Files;

namespace RuTeams.Application.Files;

public interface IFileService
{
    Task<Result<FileDto>> UploadAsync(Stream content, string originalName, string contentType, long sizeBytes, CancellationToken ct);
    Task<Result<FileDownload>> OpenAsync(Guid fileId, CancellationToken ct);
    Task<Result<FileDto>> GetMetadataAsync(Guid fileId, CancellationToken ct);
    Task<Result<PagedResult<FileDto>>> ListMineAsync(int page, int pageSize, CancellationToken ct);
}