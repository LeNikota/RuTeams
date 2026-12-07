using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Assignments;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Channels;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Teams;
using RuTeams.IntegrationTests.Infrastructure;
using Shouldly;

namespace RuTeams.IntegrationTests.Assignments;

public sealed class AssignmentsEndpointsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Owner_creates_assignment_with_deadline_and_file()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("AssignmentCreate");
        var file = await UploadAsync(Client, "brief.pdf", "application/pdf", [1, 2, 3]);
        var deadline = DateTime.UtcNow.AddDays(3);

        var response = await Client.PostAsJsonAsync(
            $"/api/channels/{channel.Id}/assignments",
            new CreateAssignmentRequest("Essay", "Write it", deadline, [file.Id]),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var assignment = await response.Content.ReadFromJsonAsync<AssignmentDto>(Ct);
        assignment!.Title.ShouldBe("Essay");
        assignment.Description.ShouldBe("Write it");
        assignment.ChannelId.ShouldBe(channel.Id);
        assignment.DeadlineUtc.ShouldNotBeNull();
        assignment.DeadlineUtc!.Value.ShouldBe(deadline, TimeSpan.FromSeconds(1));
        assignment.Files.ShouldHaveSingleItem().Id.ShouldBe(file.Id);
        assignment.MyStatus.ShouldBe("NotStarted");
        assignment.SubmissionCount.ShouldBe(0);
        assignment.UpdatedAtUtc.ShouldBe(assignment.CreatedAtUtc);
        response.Headers.Location.ShouldNotBeNull();
    }

    [Fact]
    public async Task Member_cannot_create_assignment()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("AssignmentDenied");
        var memberClient = await JoinAsync(team, await RegisterAsync());

        var response = await memberClient.PostAsJsonAsync(
            $"/api/channels/{channel.Id}/assignments",
            new CreateAssignmentRequest("Nope", "Body", null, []),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(response)).Code.ShouldBe("NotTeamOwner");
    }

    [Fact]
    public async Task Past_deadline_is_accepted()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("AssignmentPastDeadline");

        var response = await Client.PostAsJsonAsync(
            $"/api/channels/{channel.Id}/assignments",
            new CreateAssignmentRequest("Late", "Body", DateTime.UtcNow.AddDays(-1), []),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await response.Content.ReadFromJsonAsync<AssignmentDto>(Ct))!.DeadlineUtc.ShouldNotBeNull();
    }

    [Fact]
    public async Task Member_lists_and_reads_assignments_but_outsider_cannot()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("AssignmentList");
        var first = await CreateAsync(channel.Id, "First");
        var second = await CreateAsync(channel.Id, "Second");
        var memberClient = await JoinAsync(team, await RegisterAsync());

        var list = await memberClient.GetFromJsonAsync<PagedResult<AssignmentDto>>($"/api/channels/{channel.Id}/assignments", Ct);

        list!.TotalCount.ShouldBe(2);
        list.Items.Select(a => a.Id).ShouldBe([second.Id, first.Id]);

        var get = await memberClient.GetAsync($"/api/assignments/{first.Id}", Ct);
        get.StatusCode.ShouldBe(HttpStatusCode.OK);

        AuthenticateAs(await RegisterAsync());

        var outsiderList = await Client.GetAsync($"/api/channels/{channel.Id}/assignments", Ct);
        outsiderList.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(outsiderList)).Code.ShouldBe("NotTeamMember");

        var outsiderGet = await Client.GetAsync($"/api/assignments/{first.Id}", Ct);
        outsiderGet.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Unknown_channel_or_assignment_returns_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var create = await Client.PostAsJsonAsync(
            $"/api/channels/{Guid.NewGuid()}/assignments",
            new CreateAssignmentRequest("Ghost", "Body", null, []),
            Ct);
        create.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(create)).Code.ShouldBe("ChannelNotFound");

        var get = await Client.GetAsync($"/api/assignments/{Guid.NewGuid()}", Ct);
        get.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(get)).Code.ShouldBe("AssignmentNotFound");
    }

    [Fact]
    public async Task Update_replaces_attachments_and_edits_fields()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("AssignmentUpdate");
        var original = await UploadAsync(Client, "original.txt", "text/plain", [1]);
        var replacement = await UploadAsync(Client, "replacement.txt", "text/plain", [2]);
        var assignment = await CreateAsync(channel.Id, "Before", "Old body", [original.Id]);

        var response = await Client.PutAsJsonAsync(
            $"/api/assignments/{assignment.Id}",
            new UpdateAssignmentRequest("After", "New body", null, [replacement.Id]),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<AssignmentDto>(Ct);
        updated!.Title.ShouldBe("After");
        updated.Description.ShouldBe("New body");
        updated.Files.ShouldHaveSingleItem().Id.ShouldBe(replacement.Id);

        var detached = await Client.GetAsync($"/api/files/{original.Id}/metadata", Ct);
        (await detached.Content.ReadFromJsonAsync<FileDto>(Ct))!.IsAttached.ShouldBeFalse();
    }

    [Fact]
    public async Task Member_cannot_update_or_delete_assignment()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("AssignmentPerms");
        var assignment = await CreateAsync(channel.Id, "Protected");
        var memberClient = await JoinAsync(team, await RegisterAsync());

        var update = await memberClient.PutAsJsonAsync(
            $"/api/assignments/{assignment.Id}",
            new UpdateAssignmentRequest("Hijack", "Body", null, []),
            Ct);
        update.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var delete = await memberClient.DeleteAsync($"/api/assignments/{assignment.Id}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Delete_removes_assignment_and_file_metadata()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("AssignmentDelete");
        var file = await UploadAsync(Client, "gone.txt", "text/plain", [1]);
        var assignment = await CreateAsync(channel.Id, "Doomed", "Body", [file.Id]);

        var delete = await Client.DeleteAsync($"/api/assignments/{assignment.Id}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var get = await Client.GetAsync($"/api/assignments/{assignment.Id}", Ct);
        get.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var metadata = await Client.GetAsync($"/api/files/{file.Id}/metadata", Ct);
        metadata.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Admin_manages_assignments_of_foreign_team()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("AssignmentAdmin");

        var admin = await TestData.RegisterAdminAsync(Client, Factory, "assignments-admin@example.com", Ct);
        var adminClient = ClientFor(admin);

        var created = await adminClient.PostAsJsonAsync(
            $"/api/channels/{channel.Id}/assignments",
            new CreateAssignmentRequest("Admin made", "Body", null, []),
            Ct);
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var assignment = await created.Content.ReadFromJsonAsync<AssignmentDto>(Ct);

        var updated = await adminClient.PutAsJsonAsync(
            $"/api/assignments/{assignment!.Id}",
            new UpdateAssignmentRequest("Admin edited", "Body", null, []),
            Ct);
        updated.StatusCode.ShouldBe(HttpStatusCode.OK);

        var deleted = await adminClient.DeleteAsync($"/api/assignments/{assignment.Id}", Ct);
        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Empty_title_returns_validation_error()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("AssignmentInvalid");

        var response = await Client.PostAsJsonAsync(
            $"/api/channels/{channel.Id}/assignments",
            new CreateAssignmentRequest("", "Body", null, []),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadErrorAsync(response)).Code.ShouldBe("Validation");
    }

    private async Task<(TeamDto Team, ChannelDto Channel)> SetupAsync(string name)
    {
        var team = await CreateTeamAsync(name);
        return (team, await CreateChannelAsync(team.Id, "General"));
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

    private async Task<HttpClient> JoinAsync(TeamDto team, AuthResponse member)
    {
        var client = ClientFor(member);
        var join = await client.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);
        join.EnsureSuccessStatusCode();
        return client;
    }

    private async Task<AssignmentDto> CreateAsync(Guid channelId, string title, string description = "Body", params Guid[] fileIds)
    {
        var response = await Client.PostAsJsonAsync(
            $"/api/channels/{channelId}/assignments",
            new CreateAssignmentRequest(title, description, null, fileIds),
            Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AssignmentDto>(Ct))!;
    }

    private async Task<FileDto> UploadAsync(HttpClient client, string fileName, string contentType, byte[] content)
    {
        var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(fileContent, "file", fileName);

        var response = await client.PostAsync("/api/files", form, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<FileDto>(Ct))!;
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
