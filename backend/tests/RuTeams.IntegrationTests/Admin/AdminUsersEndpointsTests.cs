using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Users;
using RuTeams.Domain.Enums;
using RuTeams.IntegrationTests.Infrastructure;
using Shouldly;

namespace RuTeams.IntegrationTests.Admin;

public sealed class AdminUsersEndpointsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Non_admin_is_forbidden_to_list_users_and_change_roles()
    {
        await ResetAsync();
        var user = await RegisterAsync();
        AuthenticateAs(user);

        var list = await Client.GetAsync("/api/admin/users", TestContext.Current.CancellationToken);
        list.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var change = await Client.PutAsJsonAsync(
            $"/api/admin/users/{user.User.Id}/role",
            new ChangeRoleRequest(UserRole.Admin),
            TestContext.Current.CancellationToken);
        change.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_lists_users_newest_first()
    {
        await ResetAsync();
        await CreateAdminClientAsync("admin-list");
        var first = await RegisterAsync();
        var second = await RegisterAsync();

        var response = await Client.GetAsync("/api/admin/users?page=1&pageSize=10", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<PagedResult<UserDto>>(TestContext.Current.CancellationToken);
        page.ShouldNotBeNull();
        page.TotalCount.ShouldBe(3);
        page.Items.Select(u => u.Id).ShouldBe([second.User.Id, first.User.Id, page.Items[2].Id]);
        page.Items[2].Role.ShouldBe("Admin");
    }

    [Fact]
    public async Task Admin_promotes_user_and_promoted_user_reaches_admin_route()
    {
        await ResetAsync();
        await CreateAdminClientAsync("admin-promotes");
        var user = await RegisterAsync();

        var change = await Client.PutAsJsonAsync(
            $"/api/admin/users/{user.User.Id}/role",
            new ChangeRoleRequest(UserRole.Admin),
            TestContext.Current.CancellationToken);
        change.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var promoted = await TestData.LoginAsync(Client, user.User.Email, TestData.Password, TestContext.Current.CancellationToken);
        promoted.User.Role.ShouldBe("Admin");
        AuthenticateAs(promoted);

        var response = await Client.GetAsync("/api/admin/users", TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_cannot_change_own_role()
    {
        await ResetAsync();
        var admin = await CreateAdminClientAsync("admin-self");

        var response = await Client.PutAsJsonAsync(
            $"/api/admin/users/{admin.User.Id}/role",
            new ChangeRoleRequest(UserRole.User),
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);
        error!.Code.ShouldBe("CannotChangeOwnRole");
    }

    [Fact]
    public async Task Demoting_the_only_admin_returns_conflict()
    {
        await ResetAsync();
        var firstAdminClient = Factory.CreateClient();
        var firstAdmin = await TestData.RegisterAdminAsync(firstAdminClient, Factory, "admin-first@example.com", TestContext.Current.CancellationToken);
        Authenticate(firstAdminClient, firstAdmin);

        var secondAdminClient = Factory.CreateClient();
        var secondAdmin = await TestData.RegisterAdminAsync(secondAdminClient, Factory, "admin-second@example.com", TestContext.Current.CancellationToken);
        Authenticate(secondAdminClient, secondAdmin);

        var demoteSecond = await firstAdminClient.PutAsJsonAsync(
            $"/api/admin/users/{secondAdmin.User.Id}/role",
            new ChangeRoleRequest(UserRole.User),
            TestContext.Current.CancellationToken);
        demoteSecond.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var response = await secondAdminClient.PutAsJsonAsync(
            $"/api/admin/users/{firstAdmin.User.Id}/role",
            new ChangeRoleRequest(UserRole.User),
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);
        error!.Code.ShouldBe("CannotDemoteLastAdmin");
    }

    [Fact]
    public async Task Changing_role_of_unknown_user_returns_not_found()
    {
        await ResetAsync();
        await CreateAdminClientAsync("admin-unknown");

        var response = await Client.PutAsJsonAsync(
            $"/api/admin/users/{Guid.NewGuid()}/role",
            new ChangeRoleRequest(UserRole.Admin),
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);
        error!.Code.ShouldBe("UserNotFound");
    }

    [Fact]
    public async Task Search_filters_users_by_email_and_display_name()
    {
        await ResetAsync();
        await CreateAdminClientAsync("admin-search");
        var alice = await RegisterAsync("alice-alpha@example.com");
        var bob = await RegisterAsync("bob-beta@example.com");

        var byEmail = await Client.GetAsync("/api/admin/users?search=alice", TestContext.Current.CancellationToken);
        byEmail.StatusCode.ShouldBe(HttpStatusCode.OK);
        var emailPage = await byEmail.Content.ReadFromJsonAsync<PagedResult<UserDto>>(TestContext.Current.CancellationToken);
        emailPage!.Items.Select(u => u.Id).ShouldBe([alice.User.Id]);

        var byName = await Client.GetAsync("/api/admin/users?search=ADMIN-", TestContext.Current.CancellationToken);
        byName.StatusCode.ShouldBe(HttpStatusCode.OK);
        var namePage = await byName.Content.ReadFromJsonAsync<PagedResult<UserDto>>(TestContext.Current.CancellationToken);
        namePage!.Items.ShouldAllBe(u => u.Email.Contains("admin-", StringComparison.OrdinalIgnoreCase));
        namePage.Items.Any(u => u.Id == bob.User.Id).ShouldBeFalse();
    }

    private async Task<AuthResponse> CreateAdminClientAsync(string emailPrefix)
    {
        var admin = await TestData.RegisterAdminAsync(Client, Factory, $"{emailPrefix}@example.com", TestContext.Current.CancellationToken);
        AuthenticateAs(admin);
        return admin;
    }

    private static void Authenticate(HttpClient client, AuthResponse auth) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
}
