using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Teams;
using RuTeams.IntegrationTests.Infrastructure;
using Shouldly;

namespace RuTeams.IntegrationTests.Teams;

public sealed class TeamsEndpointsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_returns_team_with_invite_code_and_owner_role()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var response = await Client.PostAsJsonAsync("/api/teams", new CreateTeamRequest("Alpha"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location.ShouldNotBeNull();
        var team = await response.Content.ReadFromJsonAsync<TeamDto>(Ct);
        team.ShouldNotBeNull();
        team.Name.ShouldBe("Alpha");
        team.InviteCode.ShouldNotBeNull();
        team.InviteCode.Length.ShouldBe(8);
        team.MyRole.ShouldBe("Owner");
        team.MemberCount.ShouldBe(1);
    }

    [Fact]
    public async Task Create_with_empty_name_returns_validation_error()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var response = await Client.PostAsJsonAsync("/api/teams", new CreateTeamRequest(""), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(Ct);
        error!.Code.ShouldBe("Validation");
    }

    [Fact]
    public async Task Anonymous_request_is_unauthorized()
    {
        await ResetAsync();

        var response = await Client.GetAsync("/api/teams", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Second_user_joins_by_code_and_sees_team_in_list()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("Joinable");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        var join = await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);
        join.StatusCode.ShouldBe(HttpStatusCode.OK);
        var joined = await join.Content.ReadFromJsonAsync<TeamDto>(Ct);
        joined!.Id.ShouldBe(team.Id);
        joined.MyRole.ShouldBe("Member");
        joined.InviteCode.ShouldBeNull();
        joined.MemberCount.ShouldBe(2);

        var list = await memberClient.GetFromJsonAsync<PagedResult<TeamDto>>("/api/teams", Ct);
        list!.Items.Select(t => t.Id).ShouldBe([team.Id]);
    }

    [Fact]
    public async Task Joining_twice_returns_conflict()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("Twice");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var second = await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var error = await second.Content.ReadFromJsonAsync<ErrorResponse>(Ct);
        error!.Code.ShouldBe("AlreadyMember");
    }

    [Fact]
    public async Task Join_with_invalid_code_returns_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var response = await Client.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest("ZZZZZZZZ"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(Ct);
        error!.Code.ShouldBe("InviteCodeInvalid");
    }

    [Fact]
    public async Task Non_member_get_returns_forbidden()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("Private");

        AuthenticateAs(await RegisterAsync());
        var response = await Client.GetAsync($"/api/teams/{team.Id}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(Ct);
        error!.Code.ShouldBe("NotTeamMember");
    }

    [Fact]
    public async Task Unknown_team_get_returns_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var response = await Client.GetAsync($"/api/teams/{Guid.NewGuid()}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(Ct);
        error!.Code.ShouldBe("TeamNotFound");
    }

    [Fact]
    public async Task Member_cannot_rename_or_delete_team()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("Owned");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var rename = await memberClient.PutAsJsonAsync($"/api/teams/{team.Id}", new UpdateTeamRequest("Hacked"), Ct);
        rename.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var delete = await memberClient.DeleteAsync($"/api/teams/{team.Id}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Owner_renames_team()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("Before");

        var response = await Client.PutAsJsonAsync($"/api/teams/{team.Id}", new UpdateTeamRequest("After"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<TeamDto>(Ct);
        updated!.Name.ShouldBe("After");
        updated.InviteCode.ShouldBe(team.InviteCode);
    }

    [Fact]
    public async Task Regenerate_invalidates_old_code()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("Rotate");
        var oldCode = team.InviteCode!;

        var response = await Client.PostAsync($"/api/teams/{team.Id}/invite-code/regenerate", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var regenerated = await response.Content.ReadFromJsonAsync<InviteCodeResponse>(Ct);
        regenerated!.InviteCode.Length.ShouldBe(8);
        regenerated.InviteCode.ShouldNotBe(oldCode);

        var late = await RegisterAsync();
        var lateClient = ClientFor(late);
        var withOld = await lateClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(oldCode), Ct);
        withOld.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var withNew = await lateClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(regenerated.InviteCode), Ct);
        withNew.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Member_cannot_regenerate_invite_code()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("NoRotate");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var response = await memberClient.PostAsync($"/api/teams/{team.Id}/invite-code/regenerate", null, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_lists_all_teams_and_renames_foreign_team()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var first = await CreateTeamAsync("Foreign one");

        var other = await RegisterAsync();
        var otherClient = ClientFor(other);
        var second = await otherClient.PostAsJsonAsync("/api/teams", new CreateTeamRequest("Foreign two"), Ct);
        var secondTeam = await second.Content.ReadFromJsonAsync<TeamDto>(Ct);

        var admin = await TestData.RegisterAdminAsync(Client, Factory, "teams-admin@example.com", Ct);
        var adminClient = ClientFor(admin);

        var list = await adminClient.GetFromJsonAsync<PagedResult<TeamDto>>("/api/teams?page=1&pageSize=50", Ct);
        list!.TotalCount.ShouldBe(2);
        list.Items.Select(t => t.Id).ShouldBe([secondTeam!.Id, first.Id]);
        list.Items.ShouldAllBe(t => t.InviteCode != null);

        var rename = await adminClient.PutAsJsonAsync($"/api/teams/{first.Id}", new UpdateTeamRequest("Admin renamed"), Ct);
        rename.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await rename.Content.ReadFromJsonAsync<TeamDto>(Ct))!.Name.ShouldBe("Admin renamed");
    }

    [Fact]
    public async Task Delete_removes_team_from_members_list()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("Doomed");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var delete = await Client.DeleteAsync($"/api/teams/{team.Id}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var list = await memberClient.GetFromJsonAsync<PagedResult<TeamDto>>("/api/teams", Ct);
        list!.TotalCount.ShouldBe(0);
        list.Items.ShouldBeEmpty();

        var get = await Client.GetAsync($"/api/teams/{team.Id}", Ct);
        get.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task List_is_paged_and_reports_total_count()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        for (var i = 0; i < 3; i++)
            await CreateTeamAsync($"Team {i}");

        var page = await Client.GetFromJsonAsync<PagedResult<TeamDto>>("/api/teams?page=1&pageSize=2", Ct);

        page!.Items.Count.ShouldBe(2);
        page.TotalCount.ShouldBe(3);
        page.TotalPages.ShouldBe(2);
        page.Items[0].Name.ShouldBe("Team 2");
    }

    private async Task<TeamDto> CreateTeamAsync(string name)
    {
        var response = await Client.PostAsJsonAsync("/api/teams", new CreateTeamRequest(name), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TeamDto>(Ct))!;
    }

    private HttpClient ClientFor(AuthResponse auth)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }
}
