using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Contracts.Submissions;
using RuTeams.Application.Services.Submissions;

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
}
