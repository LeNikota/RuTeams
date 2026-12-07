using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Users;

namespace RuTeams.Application.Services.Users;

public interface IUserAdminService
{
    Task<Result<PagedResult<UserDto>>> ListAsync(int page, int pageSize, string? search, CancellationToken ct);
    Task<Result> ChangeRoleAsync(Guid userId, ChangeRoleRequest request, CancellationToken ct);
}
