using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Submissions;
using RuTeams.Application.Services.Submissions;
using RuTeams.Domain.Enums;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class SubmissionsController(ISubmissionService submissionService) : ControllerBase
{
    [HttpGet("assignments/{assignmentId:guid}/submissions/me")]
    public async Task<IActionResult> GetMine(Guid assignmentId, CancellationToken ct) =>
        this.ToActionResult(await submissionService.GetMineAsync(assignmentId, ct));

    [HttpPost("assignments/{assignmentId:guid}/submissions")]
    [ValidationFilter<SubmitAssignmentRequest>]
    public async Task<IActionResult> Submit(Guid assignmentId, SubmitAssignmentRequest request, CancellationToken ct) =>
        this.ToActionResult(await submissionService.SubmitAsync(assignmentId, request, ct));

    [HttpDelete("assignments/{assignmentId:guid}/submissions/me")]
    public async Task<IActionResult> Withdraw(Guid assignmentId, CancellationToken ct) =>
        this.ToActionResult(await submissionService.WithdrawAsync(assignmentId, ct));

    [HttpGet("assignments/{assignmentId:guid}/submissions")]
    public async Task<IActionResult> List(
        Guid assignmentId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        [FromQuery] SubmissionStatus? status = null,
        CancellationToken ct = default) =>
        this.ToActionResult(await submissionService.ListAsync(assignmentId, page, pageSize, status, ct));

    [HttpPost("assignments/{assignmentId:guid}/submissions/{studentId:guid}/grade")]
    [ValidationFilter<GradeSubmissionRequest>]
    public async Task<IActionResult> Grade(Guid assignmentId, Guid studentId, GradeSubmissionRequest request, CancellationToken ct) =>
        this.ToActionResult(await submissionService.GradeAsync(assignmentId, studentId, request, ct));

    [HttpPost("assignments/{assignmentId:guid}/submissions/{studentId:guid}/return")]
    [ValidationFilter<ReturnForRevisionRequest>]
    public async Task<IActionResult> ReturnForRevision(Guid assignmentId, Guid studentId, ReturnForRevisionRequest request, CancellationToken ct) =>
        this.ToActionResult(await submissionService.ReturnForRevisionAsync(assignmentId, studentId, request, ct));
}
