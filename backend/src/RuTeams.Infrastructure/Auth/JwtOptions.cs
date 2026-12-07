namespace RuTeams.Infrastructure.Auth;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "RuTeams";
    public string Audience { get; set; } = "RuTeams";
    public string Secret { get; set; } = "";
    public int AccessTokenLifetimeMinutes { get; set; } = 1440;
}