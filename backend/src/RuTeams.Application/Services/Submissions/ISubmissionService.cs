using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Submissions;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Services.Submissions;

public interface ISubmissionService
{
    Task<Result<SubmissionDto>> GetMineAsync(Guid assignmentId, CancellationToken ct);
    Task<Result<PagedResult<SubmissionDto>>> ListAsync(Guid assignmentId, int page, int pageSize, SubmissionStatus? status, CancellationToken ct);
    Task<Result<SubmissionDto>> SubmitAsync(Guid assignmentId, SubmitAssignmentRequest request, CancellationToken ct);
    Task<Result<SubmissionDto>> WithdrawAsync(Guid assignmentId, CancellationToken ct);
    Task<Result<SubmissionDto>> GradeAsync(Guid assignmentId, Guid studentId, GradeSubmissionRequest request, CancellationToken ct);
    Task<Result<SubmissionDto>> ReturnForRevisionAsync(Guid assignmentId, Guid studentId, ReturnForRevisionRequest request, CancellationToken ct);
}
