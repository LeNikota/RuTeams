using Microsoft.EntityFrameworkCore;
using RuTeams.Infrastructure.Persistence;

namespace RuTeams.Api.Infrastructure;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        if (!configuration.GetValue("Database:ApplyMigrationsOnStartup", true))
            return;

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        for (var attempt = 1; attempt <= 10; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync();
                return;
            }
            catch (Exception ex) when (attempt < 10)
            {
                logger.LogWarning(ex, "Database migration attempt {Attempt} failed; retrying in 3 seconds", attempt);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }
    }
}