using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Services.Auth;

namespace RuTeams.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [ValidationFilter<RegisterRequest>]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await authService.RegisterAsync(request, ct);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Me), null, result.Value)
            : this.ToActionResult(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ValidationFilter<LoginRequest>]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);

        return this.ToActionResult(result);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var result = await authService.GetMeAsync(ct);

        return this.ToActionResult(result);
    }
}