using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Submissions;

namespace RuTeams.Application.Services.Submissions;

public interface ISubmissionService
{
    Task<Result<SubmissionDto>> GetMineAsync(Guid assignmentId, CancellationToken ct);
    Task<Result<SubmissionDto>> SubmitAsync(Guid assignmentId, SubmitAssignmentRequest request, CancellationToken ct);
    Task<Result<SubmissionDto>> WithdrawAsync(Guid assignmentId, CancellationToken ct);
}
