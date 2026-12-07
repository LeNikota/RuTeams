using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Assignments;

namespace RuTeams.Application.Services.Assignments;

public interface IAssignmentService
{
    Task<Result<AssignmentDto>> CreateAsync(Guid channelId, CreateAssignmentRequest request, CancellationToken ct);
    Task<Result<PagedResult<AssignmentDto>>> ListAsync(Guid channelId, int page, int pageSize, CancellationToken ct);
    Task<Result<AssignmentDto>> GetAsync(Guid assignmentId, CancellationToken ct);
    Task<Result<AssignmentDto>> UpdateAsync(Guid assignmentId, UpdateAssignmentRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid assignmentId, CancellationToken ct);
}
