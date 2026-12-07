using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Channels;
using RuTeams.Application.Contracts.Teams;
using RuTeams.IntegrationTests.Infrastructure;
using Shouldly;

namespace RuTeams.IntegrationTests.Channels;

public sealed class ChannelsEndpointsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Owner_creates_channel()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("ChanOwned");

        var response = await Client.PostAsJsonAsync($"/api/teams/{team.Id}/channels", new CreateChannelRequest("General"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var channel = await response.Content.ReadFromJsonAsync<ChannelDto>(Ct);
        channel!.Name.ShouldBe("General");
        channel.TeamId.ShouldBe(team.Id);
        response.Headers.Location.ShouldNotBeNull();
    }

    [Fact]
    public async Task Duplicate_name_with_different_case_returns_conflict()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("ChanDup");
        await CreateChannelAsync(team.Id, "General");

        var response = await Client.PostAsJsonAsync($"/api/teams/{team.Id}/channels", new CreateChannelRequest("  general "), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadErrorAsync(response)).Code.ShouldBe("ChannelNameTaken");
    }

    [Fact]
    public async Task Same_name_in_different_teams_is_allowed()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var first = await CreateTeamAsync("ChanA");
        var second = await CreateTeamAsync("ChanB");
        await CreateChannelAsync(first.Id, "General");

        var response = await Client.PostAsJsonAsync($"/api/teams/{second.Id}/channels", new CreateChannelRequest("General"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Member_lists_channels_newest_first()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("ChanList");
        await CreateChannelAsync(team.Id, "First");
        await CreateChannelAsync(team.Id, "Second");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var page = await memberClient.GetFromJsonAsync<PagedResult<ChannelDto>>($"/api/teams/{team.Id}/channels", Ct);

        page!.TotalCount.ShouldBe(2);
        page.Items[0].Name.ShouldBe("Second");
        page.Items[1].Name.ShouldBe("First");
    }

    [Fact]
    public async Task Non_member_cannot_list_or_get_channel()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("ChanClosed");
        var channel = await CreateChannelAsync(team.Id, "Secret");

        AuthenticateAs(await RegisterAsync());
        var list = await Client.GetAsync($"/api/teams/{team.Id}/channels", Ct);
        list.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(list)).Code.ShouldBe("NotTeamMember");

        var get = await Client.GetAsync($"/api/channels/{channel.Id}", Ct);
        get.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Member_cannot_create_or_update_channel()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var team = await CreateTeamAsync("ChanNoWrite");
        var channel = await CreateChannelAsync(team.Id, "General");

        var member = await RegisterAsync();
        var memberClient = ClientFor(member);
        await memberClient.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);

        var create = await memberClient.PostAsJsonAsync($"/api/teams/{team.Id}/channels", new CreateChannelRequest("Rogue"), Ct);
        create.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(create)).Code.ShouldBe("NotTeamOwner");

        var update = await memberClient.PutAsJsonAsync($"/api/channels/{channel.Id}", new UpdateChannelRequest("Renamed"), Ct);
        update.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var delete = await memberClient.DeleteAsync($"/api/channels/{channel.Id}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Owner_renames_channel()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("ChanRename");
        var channel = await CreateChannelAsync(team.Id, "Before");

        var response = await Client.PutAsJsonAsync($"/api/channels/{channel.Id}", new UpdateChannelRequest("After"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<ChannelDto>(Ct);
        updated!.Name.ShouldBe("After");
        updated.Id.ShouldBe(channel.Id);
    }

    [Fact]
    public async Task Rename_to_existing_name_returns_conflict()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("ChanRenameDup");
        await CreateChannelAsync(team.Id, "General");
        var other = await CreateChannelAsync(team.Id, "Random");

        var response = await Client.PutAsJsonAsync($"/api/channels/{other.Id}", new UpdateChannelRequest("GENERAL"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadErrorAsync(response)).Code.ShouldBe("ChannelNameTaken");
    }

    [Fact]
    public async Task Rename_to_own_name_succeeds()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("ChanSelfRename");
        var channel = await CreateChannelAsync(team.Id, "General");

        var response = await Client.PutAsJsonAsync($"/api/channels/{channel.Id}", new UpdateChannelRequest("General"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Delete_removes_channel()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("ChanDelete");
        var channel = await CreateChannelAsync(team.Id, "Doomed");

        var delete = await Client.DeleteAsync($"/api/channels/{channel.Id}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var get = await Client.GetAsync($"/api/channels/{channel.Id}", Ct);
        get.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(get)).Code.ShouldBe("ChannelNotFound");
    }

    [Fact]
    public async Task Unknown_team_returns_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var create = await Client.PostAsJsonAsync($"/api/teams/{Guid.NewGuid()}/channels", new CreateChannelRequest("Ghost"), Ct);
        create.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(create)).Code.ShouldBe("TeamNotFound");

        var list = await Client.GetAsync($"/api/teams/{Guid.NewGuid()}/channels", Ct);
        list.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Empty_name_returns_validation_error()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("ChanInvalid");

        var response = await Client.PostAsJsonAsync($"/api/teams/{team.Id}/channels", new CreateChannelRequest(""), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadErrorAsync(response)).Code.ShouldBe("Validation");
    }

    [Fact]
    public async Task Admin_creates_channel_in_foreign_team()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var team = await CreateTeamAsync("ChanForeign");

        var admin = await TestData.RegisterAdminAsync(Client, Factory, "channels-admin@example.com", Ct);
        var adminClient = ClientFor(admin);

        var create = await adminClient.PostAsJsonAsync($"/api/teams/{team.Id}/channels", new CreateChannelRequest("Admin channel"), Ct);
        create.StatusCode.ShouldBe(HttpStatusCode.Created);

        var rename = await adminClient.PutAsJsonAsync($"/api/channels/{(await create.Content.ReadFromJsonAsync<ChannelDto>(Ct))!.Id}", new UpdateChannelRequest("Renamed"), Ct);
        rename.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task<TeamDto> CreateTeamAsync(string name)
    {
        var response = await Client.PostAsJsonAsync("/api/teams", new CreateTeamRequest(name), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TeamDto>(Ct))!;
    }

    private async Task<ChannelDto> CreateChannelAsync(Guid teamId, string name)
    {
        var response = await Client.PostAsJsonAsync($"/api/teams/{teamId}/channels", new CreateChannelRequest(name), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ChannelDto>(Ct))!;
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
