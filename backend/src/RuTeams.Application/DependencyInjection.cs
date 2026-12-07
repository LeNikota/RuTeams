using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RuTeams.Application.Security;
using RuTeams.Application.Services.Auth;

namespace RuTeams.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITeamAccessService, TeamAccessService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddValidatorsFromAssemblyContaining<TeamAccessService>();
        return services;
    }
}