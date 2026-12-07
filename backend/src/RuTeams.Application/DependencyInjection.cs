using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RuTeams.Application.Security;

namespace RuTeams.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITeamAccessService, TeamAccessService>();
        services.AddValidatorsFromAssemblyContaining<TeamAccessService>();
        return services;
    }
}