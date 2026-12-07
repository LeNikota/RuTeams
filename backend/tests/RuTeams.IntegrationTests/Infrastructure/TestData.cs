using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Domain.Enums;
using RuTeams.Infrastructure.Persistence;

namespace RuTeams.IntegrationTests.Infrastructure;

public static class TestData
{
    public const string Password = "Password1";
    public const string DisplayName = "User";

    public static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    public static RegisterRequest Register(string? email = null, string? password = null, string? displayName = null) =>
        new(email ?? NewEmail(), displayName ?? DisplayName, password ?? Password);

    public static async Task<AuthResponse> RegisterAsync(HttpClient client, string? email = null, CancellationToken ct = default)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", Register(email), ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(ct))!;
    }

    public static async Task<AuthResponse> LoginAsync(HttpClient client, string email, string password, CancellationToken ct = default)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(ct))!;
    }

    public static async Task PromoteToAdminAsync(ApiFactory factory, Guid userId, CancellationToken ct = default)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.FirstAsync(u => u.Id == userId, ct);
        user.SetRole(UserRole.Admin);
        await db.SaveChangesAsync(ct);
    }

    public static async Task<AuthResponse> RegisterAdminAsync(HttpClient client, ApiFactory factory, string? email = null, CancellationToken ct = default)
    {
        var auth = await RegisterAsync(client, email, ct);
        await PromoteToAdminAsync(factory, auth.User.Id, ct);
        return await LoginAsync(client, auth.User.Email, Password, ct);
    }
}