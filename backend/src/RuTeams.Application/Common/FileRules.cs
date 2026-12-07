namespace RuTeams.Application.Common;

public static class FileRules
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;
    public const int MaxFilesPerEntity = 10;

    public static readonly string[] BlockedExtensions =
    [
        ".exe", ".dll", ".so", ".sh", ".bat", ".cmd", ".ps1", ".js", ".msi", ".jar", ".vbs", ".scr", ".com", ".apk", ".dmg", ".iso"
    ];

    public static bool IsAllowed(string originalName) =>
        !BlockedExtensions.Contains(Path.GetExtension(originalName).ToLowerInvariant());
}