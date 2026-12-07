using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Files;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api/files")]
[Authorize]
public sealed class FilesController(IFileService fileService) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit((long)FileRules.MaxFileSizeBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return this.ToActionResult(Result.Failure<FileDto>(Error.Validation("file", "A file is required.")));

        await using var stream = file.OpenReadStream();
        var result = await fileService.UploadAsync(stream, file.FileName, file.ContentType, file.Length, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Metadata), new { fileId = result.Value.Id }, result.Value)
            : this.ToActionResult(result);
    }

    [HttpGet("{fileId:guid}")]
    public async Task<IActionResult> Download(Guid fileId, CancellationToken ct)
    {
        var result = await fileService.OpenAsync(fileId, ct);

        if (result.IsFailure)
            return this.ToActionResult(result);

        var download = result.Value;
        return File(download.Content, download.ContentType, download.FileName);
    }

    [HttpGet("{fileId:guid}/metadata")]
    public async Task<IActionResult> Metadata(Guid fileId, CancellationToken ct)
    {
        var result = await fileService.GetMetadataAsync(fileId, ct);

        return this.ToActionResult(result);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> ListMine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        CancellationToken ct = default)
    {
        var result = await fileService.ListMineAsync(page, pageSize, ct);

        return this.ToActionResult(result);
    }
}