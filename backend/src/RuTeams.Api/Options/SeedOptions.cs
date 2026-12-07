namespace RuTeams.Api.Options;

public sealed class SeedOptions
{
    public string AdminEmail { get; set; } = "";
    public string AdminPassword { get; set; } = "";
    public string AdminDisplayName { get; set; } = "Administrator";
}