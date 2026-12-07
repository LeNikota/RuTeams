using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Abstractions;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Users;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Services.Auth;

public sealed class AuthService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator tokenGenerator,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IAuthService
{
    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, ct))
            return Result.Failure<AuthResponse>(Errors.EmailAlreadyRegistered());

        var user = User.Create(
            request.Email,
            request.DisplayName,
            passwordHasher.Hash(request.Password),
            UserRole.User,
            timeProvider.GetUtcNow().UtcDateTime);

        db.Users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(CreateAuthResponse(user));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

        if (user is null || !passwordHasher.Verify(user.PasswordHash, request.Password))
            return Result.Failure<AuthResponse>(Errors.InvalidCredentials());

        return Result.Success(CreateAuthResponse(user));
    }

    public async Task<Result<UserDto>> GetMeAsync(CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<UserDto>(Errors.Unauthorized());

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);

        return user is null
            ? Result.Failure<UserDto>(Errors.UserNotFound())
            : Result.Success(ToDto(user));
    }

    private AuthResponse CreateAuthResponse(User user)
    {
        var (token, expiresAtUtc) = tokenGenerator.Generate(user);
        return new AuthResponse(token, expiresAtUtc, ToDto(user));
    }

    private static UserDto ToDto(User user) =>
        new(user.Id, user.Email, user.DisplayName, user.Role.ToString(), user.CreatedAtUtc);
}