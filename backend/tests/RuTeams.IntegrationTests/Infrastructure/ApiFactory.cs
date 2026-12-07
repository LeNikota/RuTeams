using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RuTeams.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace RuTeams.IntegrationTests.Infrastructure;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string JwtSecret = "integration-test-secret-value-with-enough-characters-0123456789";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("ruteams_tests")
        .Build();

    public string UploadRoot { get; } = Path.Combine(Path.GetTempPath(), $"ruteams-tests-{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = _database.GetConnectionString(),
            ["Jwt:Secret"] = JwtSecret,
            ["Jwt:Issuer"] = "RuTeams",
            ["Jwt:Audience"] = "RuTeams",
            ["FileStorage:RootPath"] = UploadRoot,
            ["Database:ApplyMigrationsOnStartup"] = "false",
            ["Seed:AdminEmail"] = "",
            ["Seed:AdminPassword"] = "",
            ["Seed:AdminDisplayName"] = ""
        }));
    }

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await _database.DisposeAsync();
        if (Directory.Exists(UploadRoot))
            Directory.Delete(UploadRoot, recursive: true);
        await base.DisposeAsync();
    }
}