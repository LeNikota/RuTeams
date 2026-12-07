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

public sealed class TeamMembersEndpointsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Member_list_shows_owner_first()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("Roster");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var response = await memberClient.GetFromJsonAsync<PagedResult<TeamMemberDto>>($"/api/teams/{team.Id}/members", Ct);

        response!.TotalCount.ShouldBe(2);
        response.Items[0].UserId.ShouldBe(owner.User.Id);
        response.Items[0].Role.ShouldBe("Owner");
        response.Items[1].UserId.ShouldBe(member.User.Id);
        response.Items[1].DisplayName.ShouldBe(member.User.DisplayName);
    }

    [Fact]
    public async Task Non_member_cannot_list_members()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("Closed");

        AuthenticateAs(await RegisterAsync());
        var response = await Client.GetAsync($"/api/teams/{team.Id}/members", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(response)).Code.ShouldBe("NotTeamMember");
    }

    [Fact]
    public async Task Non_owner_cannot_add_member()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("AddDenied");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var outsider = await RegisterAsync();
        var response = await memberClient.PostAsJsonAsync($"/api/teams/{team.Id}/members", new AddMemberRequest(outsider.User.Id), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(response)).Code.ShouldBe("NotTeamOwner");
    }

    [Fact]
    public async Task Owner_adds_existing_user()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("AddOk");
        var candidate = await RegisterAsync();

        var response = await Client.PostAsJsonAsync($"/api/teams/{team.Id}/members", new AddMemberRequest(candidate.User.Id), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var added = await response.Content.ReadFromJsonAsync<TeamMemberDto>(Ct);
        added!.UserId.ShouldBe(candidate.User.Id);
        added.Email.ShouldBe(candidate.User.Email);
        added.Role.ShouldBe("Member");
    }

    [Fact]
    public async Task Adding_existing_member_returns_conflict()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("AddTwice");
        var candidate = await RegisterAsync();
        await Client.PostAsJsonAsync($"/api/teams/{team.Id}/members", new AddMemberRequest(candidate.User.Id), Ct);

        var response = await Client.PostAsJsonAsync($"/api/teams/{team.Id}/members", new AddMemberRequest(candidate.User.Id), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadErrorAsync(response)).Code.ShouldBe("AlreadyMember");
    }

    [Fact]
    public async Task Adding_unknown_user_returns_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("AddGhost");

        var response = await Client.PostAsJsonAsync($"/api/teams/{team.Id}/members", new AddMemberRequest(Guid.NewGuid()), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(response)).Code.ShouldBe("UserNotFound");
    }

    [Fact]
    public async Task Owner_removes_member_and_that_member_loses_access()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("RemoveMe");
        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var remove = await Client.DeleteAsync($"/api/teams/{team.Id}/members/{member.User.Id}", Ct);

        remove.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var access = await memberClient.GetAsync($"/api/teams/{team.Id}", Ct);
        access.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var members = await Client.GetFromJsonAsync<PagedResult<TeamMemberDto>>($"/api/teams/{team.Id}/members", Ct);
        members!.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task Owner_cannot_remove_self()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("SelfRemove");

        var response = await Client.DeleteAsync($"/api/teams/{team.Id}/members/{owner.User.Id}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadErrorAsync(response)).Code.ShouldBe("CannotRemoveSelf");
    }

    [Fact]
    public async Task Removing_non_member_returns_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("RemoveGhost");

        var response = await Client.DeleteAsync($"/api/teams/{team.Id}/members/{Guid.NewGuid()}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(response)).Code.ShouldBe("TeamMemberNotFound");
    }

    [Fact]
    public async Task Admin_removes_owner()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("AdminKick");

        var admin = await TestData.RegisterAdminAsync(Client, Factory, "members-admin@example.com", Ct);
        var adminClient = ClientFor(admin);

        var response = await adminClient.DeleteAsync($"/api/teams/{team.Id}/members/{owner.User.Id}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var removed = await Client.GetAsync($"/api/teams/{team.Id}", Ct);
        removed.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Transfer_ownership_moves_rights()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("Handover");

        var heir = await RegisterAsync();
        var heirClient = ClientFor(heir);
        await heirClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var transfer = await Client.PostAsJsonAsync($"/api/teams/{team.Id}/transfer-ownership", new TransferOwnershipRequest(heir.User.Id), Ct);
        transfer.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var oldRename = await Client.PutAsJsonAsync($"/api/teams/{team.Id}", new UpdateTeamRequest("Old owner"), Ct);
        oldRename.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var newRename = await heirClient.PutAsJsonAsync($"/api/teams/{team.Id}", new UpdateTeamRequest("New owner"), Ct);
        newRename.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Transfer_ownership_to_non_member_returns_forbidden()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("Stranger");
        var outsider = await RegisterAsync();

        var response = await Client.PostAsJsonAsync($"/api/teams/{team.Id}/transfer-ownership", new TransferOwnershipRequest(outsider.User.Id), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(response)).Code.ShouldBe("NotTeamMember");
    }

    [Fact]
    public async Task Member_cannot_transfer_ownership()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("NoTransfer");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var response = await memberClient.PostAsJsonAsync($"/api/teams/{team.Id}/transfer-ownership", new TransferOwnershipRequest(member.User.Id), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task<TeamDto> CreateTeamAsync(string name)
    {
        var response = await Client.PostAsJsonAsync("/api/teams", new CreateTeamRequest(name), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TeamDto>(Ct))!;
    }

    private async Task<ErrorResponse> ReadErrorAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ErrorResponse>(Ct))!;

    private HttpClient ClientFor(AuthResponse auth)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return client;
    }
}