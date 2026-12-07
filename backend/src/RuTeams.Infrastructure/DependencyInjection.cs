using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RuTeams.Application.Abstractions;
using RuTeams.Application.Common;
using RuTeams.Infrastructure.Auth;
using RuTeams.Infrastructure.Common;
using RuTeams.Infrastructure.Files;
using RuTeams.Infrastructure.Persistence;

namespace RuTeams.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("Default")));
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.Configure<FileStorageOptions>(configuration.GetSection("FileStorage"));

        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IInviteCodeGenerator, InviteCodeGenerator>();
        services.AddSingleton(TimeProvider.System);
        services.AddHostedService<OrphanFileCleanupService>();

        return services;
    }
}