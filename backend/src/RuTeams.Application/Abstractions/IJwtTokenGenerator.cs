using RuTeams.Domain.Entities;

namespace RuTeams.Application.Abstractions;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAtUtc) Generate(User user);
}