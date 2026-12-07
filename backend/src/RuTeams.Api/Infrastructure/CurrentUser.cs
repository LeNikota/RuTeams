using System.Security.Claims;
using RuTeams.Application.Common;
using RuTeams.Domain.Enums;

namespace RuTeams.Api.Infrastructure;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public Guid? UserId => Guid.TryParse(Principal?.FindFirstValue("sub"), out var id) ? id : null;

    public string? Email => Principal?.FindFirstValue("email");

    public bool IsAdmin => Principal?.FindAll("role").Any(c => c.Value == nameof(UserRole.Admin)) ?? false;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;
}