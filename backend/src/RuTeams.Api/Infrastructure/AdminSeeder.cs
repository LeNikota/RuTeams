using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RuTeams.Api.Options;
using RuTeams.Application.Abstractions;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;
using RuTeams.Infrastructure.Persistence;

namespace RuTeams.Api.Infrastructure;

public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services, ILogger logger)
    {
        await using var scope = services.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value;

        if (string.IsNullOrWhiteSpace(options.AdminEmail) || string.IsNullOrWhiteSpace(options.AdminPassword))
            return;

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
            return;

        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var admin = User.Create(
            options.AdminEmail,
            options.AdminDisplayName,
            passwordHasher.Hash(options.AdminPassword),
            UserRole.Admin,
            DateTime.UtcNow);

        db.Users.Add(admin);
        await db.SaveChangesAsync(CancellationToken.None);

        logger.LogInformation("Seeded administrator account {Email}", admin.Email);
    }
}