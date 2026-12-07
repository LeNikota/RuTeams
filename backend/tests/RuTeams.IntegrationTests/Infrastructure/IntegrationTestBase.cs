using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Infrastructure.Persistence;

namespace RuTeams.IntegrationTests.Infrastructure;

public abstract class IntegrationTestBase(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string ResetSql =
        """
        TRUNCATE TABLE "AssignmentSubmissions", "StoredFiles", "Comments", "Assignments", "Posts", "Channels", "TeamMembers", "Teams", "Users" CASCADE;
        """;

    protected ApiFactory Factory { get; } = factory;

    protected HttpClient Client { get; } = factory.CreateClient();

    protected async Task<AuthResponse> RegisterAsync(string? email = null)
    {
        await ResetAsync();

        var response = await Client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            email ?? $"user-{Guid.NewGuid():N}@example.com",
            "User",
            "Password1"));

        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return auth!;
    }

    protected void AuthenticateAs(AuthResponse auth) =>
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

    protected async Task ResetAsync()
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlRawAsync(ResetSql);
    }
}