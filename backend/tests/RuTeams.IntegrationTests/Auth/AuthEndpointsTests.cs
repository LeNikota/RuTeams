using System.Net;
using System.Net.Http.Json;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Users;
using RuTeams.IntegrationTests.Infrastructure;
using Shouldly;

namespace RuTeams.IntegrationTests.Auth;

public sealed class AuthEndpointsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Register_returns_created_with_token_and_user_role()
    {
        await ResetAsync();
        var request = TestData.Register();

        var response = await Client.PostAsJsonAsync("/api/auth/register", request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location.ShouldNotBeNull();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(TestContext.Current.CancellationToken);
        auth.ShouldNotBeNull();
        auth.Token.ShouldNotBeNullOrWhiteSpace();
        auth.User.Role.ShouldBe("User");
        auth.User.Email.ShouldBe(request.Email);
        auth.User.DisplayName.ShouldBe(request.DisplayName);
        auth.ExpiresAtUtc.ShouldBeGreaterThan(DateTime.UtcNow);
    }

    [Fact]
    public async Task Register_with_duplicate_email_in_different_casing_returns_conflict()
    {
        await ResetAsync();
        var request = TestData.Register();

        var first = await Client.PostAsJsonAsync("/api/auth/register", request, TestContext.Current.CancellationToken);
        first.StatusCode.ShouldBe(HttpStatusCode.Created);

        var duplicate = request with { Email = request.Email.ToUpperInvariant() };
        var response = await Client.PostAsJsonAsync("/api/auth/register", duplicate, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);
        error!.Code.ShouldBe("EmailAlreadyRegistered");
    }

    [Fact]
    public async Task Register_with_weak_password_returns_validation_error()
    {
        await ResetAsync();
        var request = TestData.Register(password: "short");

        var response = await Client.PostAsJsonAsync("/api/auth/register", request, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);
        error!.Code.ShouldBe("Validation");
        error.Errors.ShouldNotBeNull();
        error.Errors.ContainsKey("password").ShouldBeTrue();
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_unauthorized()
    {
        await ResetAsync();
        var request = TestData.Register();
        await RegisterAsync(request.Email);

        var response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(request.Email, "WrongPassword1"),
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);
        error!.Code.ShouldBe("InvalidCredentials");
    }

    [Fact]
    public async Task Login_with_valid_credentials_returns_token()
    {
        await ResetAsync();
        var request = TestData.Register();
        await RegisterAsync(request.Email);

        var response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(request.Email, request.Password),
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(TestContext.Current.CancellationToken);
        auth!.Token.ShouldNotBeNullOrWhiteSpace();
        auth.User.Email.ShouldBe(request.Email);
    }

    [Fact]
    public async Task Me_without_token_returns_unauthorized()
    {
        await ResetAsync();
        using var anonymous = Factory.CreateClient();

        var response = await anonymous.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_with_token_returns_current_user()
    {
        await ResetAsync();
        var request = TestData.Register();
        var auth = await RegisterAsync(request.Email);
        AuthenticateAs(auth);

        var response = await Client.GetAsync("/api/auth/me", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var user = await response.Content.ReadFromJsonAsync<UserDto>(TestContext.Current.CancellationToken);
        user!.Email.ShouldBe(request.Email);
        user.Id.ShouldBe(auth.User.Id);
    }
}