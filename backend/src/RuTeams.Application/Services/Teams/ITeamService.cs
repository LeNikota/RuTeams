using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Teams;

namespace RuTeams.Application.Services.Teams;

public interface ITeamService
{
    Task<Result<TeamDto>> CreateAsync(CreateTeamRequest request, CancellationToken ct);
    Task<Result<PagedResult<TeamDto>>> ListAsync(int page, int pageSize, CancellationToken ct);
    Task<Result<TeamDto>> GetAsync(Guid teamId, CancellationToken ct);
    Task<Result<TeamDto>> UpdateAsync(Guid teamId, UpdateTeamRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid teamId, CancellationToken ct);
    Task<Result<TeamDto>> JoinByCodeAsync(JoinTeamRequest request, CancellationToken ct);
    Task<Result<InviteCodeResponse>> RegenerateInviteCodeAsync(Guid teamId, CancellationToken ct);
    Task<Result<PagedResult<TeamMemberDto>>> ListMembersAsync(Guid teamId, int page, int pageSize, CancellationToken ct);
    Task<Result<TeamMemberDto>> AddMemberAsync(Guid teamId, AddMemberRequest request, CancellationToken ct);
    Task<Result> RemoveMemberAsync(Guid teamId, Guid userId, CancellationToken ct);
    Task<Result> TransferOwnershipAsync(Guid teamId, TransferOwnershipRequest request, CancellationToken ct);
}
