using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Users;
using RuTeams.Application.Services.Users;
using RuTeams.Domain.Enums;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = nameof(UserRole.Admin))]
public sealed class AdminUsersController(IUserAdminService userAdminService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationExtensions.DefaultPageSize,
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var result = await userAdminService.ListAsync(page, pageSize, search, ct);

        return this.ToActionResult(result);
    }

    [HttpPut("{userId:guid}/role")]
    [ValidationFilter<ChangeRoleRequest>]
    public async Task<IActionResult> ChangeRole(Guid userId, ChangeRoleRequest request, CancellationToken ct)
    {
        var result = await userAdminService.ChangeRoleAsync(userId, request, ct);

        return this.ToActionResult(result);
    }
}
