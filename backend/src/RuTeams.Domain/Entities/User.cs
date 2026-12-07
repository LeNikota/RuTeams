using RuTeams.Domain.Common;
using RuTeams.Domain.Enums;

namespace RuTeams.Domain.Entities;

public sealed class User : Entity
{
    private User() { }

    public string Email { get; private set; } = "";
    public string NormalizedEmail { get; private set; } = "";
    public string DisplayName { get; private set; } = "";
    public string PasswordHash { get; private set; } = "";
    public UserRole Role { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public ICollection<TeamMember> Memberships { get; private set; } = [];

    public static User Create(string email, string displayName, string passwordHash, UserRole role, DateTime utcNow)
    {
        var trimmedEmail = email.Trim();

        return new User
        {
            Email = trimmedEmail,
            NormalizedEmail = trimmedEmail.ToLowerInvariant(),
            DisplayName = displayName.Trim(),
            PasswordHash = passwordHash,
            Role = role,
            CreatedAtUtc = utcNow
        };
    }

    public void Rename(string displayName) => DisplayName = displayName.Trim();

    public void SetRole(UserRole role) => Role = role;

    public void SetPasswordHash(string hash) => PasswordHash = hash;
}