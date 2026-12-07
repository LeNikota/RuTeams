namespace RuTeams.Infrastructure.Files;

public sealed class FileStorageOptions
{
    public string RootPath { get; set; } = "uploads";
    public int OrphanRetentionHours { get; set; } = 24;
    public int CleanupIntervalMinutes { get; set; } = 60;
}