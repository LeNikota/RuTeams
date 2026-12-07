using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Users;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Services.Users;

public sealed class UserAdminService(IAppDbContext db, IUnitOfWork unitOfWork, ICurrentUser currentUser) : IUserAdminService
{
    public async Task<Result<PagedResult<UserDto>>> ListAsync(int page, int pageSize, string? search, CancellationToken ct)
    {
        var (normalizedPage, normalizedPageSize) = PaginationExtensions.Normalize(page, pageSize);
        var query = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(u => u.Email.ToLower().Contains(term) || u.DisplayName.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync(ct);
        var users = await query
            .OrderByDescending(u => u.CreatedAtUtc)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(ct);

        return Result.Success(new PagedResult<UserDto>(users.Select(ToDto).ToList(), normalizedPage, normalizedPageSize, totalCount));
    }

    public async Task<Result> ChangeRoleAsync(Guid userId, ChangeRoleRequest request, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
            return Result.Failure(Errors.UserNotFound());

        if (user.Id == currentUser.UserId && user.Role != request.Role)
            return Result.Failure(Errors.CannotChangeOwnRole());

        if (user.Role == UserRole.Admin && request.Role != UserRole.Admin
            && await db.Users.CountAsync(u => u.Role == UserRole.Admin, ct) == 1)
            return Result.Failure(Errors.CannotDemoteLastAdmin());

        user.SetRole(request.Role);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    private static UserDto ToDto(User user) =>
        new(user.Id, user.Email, user.DisplayName, user.Role.ToString(), user.CreatedAtUtc);
}
