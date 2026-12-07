using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Channels;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Posts;
using RuTeams.Application.Contracts.Teams;
using RuTeams.IntegrationTests.Infrastructure;
using Shouldly;

namespace RuTeams.IntegrationTests.Posts;

public sealed class PostsEndpointsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Member_creates_post_with_files()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("PostCreate");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);

        var first = await UploadAsync(memberClient, "first.txt", "text/plain", "one"u8.ToArray());
        var second = await UploadAsync(memberClient, "second.pdf", "application/pdf", "two"u8.ToArray());

        var response = await memberClient.PostAsJsonAsync(
            $"/api/channels/{channel.Id}/posts",
            new CreatePostRequest("Hello", "Body", [first.Id, second.Id]),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var post = await response.Content.ReadFromJsonAsync<PostDto>(Ct);
        post!.Title.ShouldBe("Hello");
        post.ChannelId.ShouldBe(channel.Id);
        post.Author.Id.ShouldBe(member.User.Id);
        post.Files.Count.ShouldBe(2);
        post.Files.ShouldAllBe(f => f.IsAttached);
        post.CommentsCount.ShouldBe(0);
        post.UpdatedAtUtc.ShouldBe(post.CreatedAtUtc);
        response.Headers.Location.ShouldNotBeNull();

        var download = await memberClient.GetAsync($"/api/files/{first.Id}", Ct);
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await download.Content.ReadAsStringAsync(Ct)).ShouldBe("one");
    }

    [Fact]
    public async Task Non_member_cannot_create_or_list_posts()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("PostClosed");

        AuthenticateAs(await RegisterAsync());

        var create = await Client.PostAsJsonAsync($"/api/channels/{channel.Id}/posts", new CreatePostRequest("Nope", "Body", []), Ct);
        create.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(create)).Code.ShouldBe("NotTeamMember");

        var list = await Client.GetAsync($"/api/channels/{channel.Id}/posts", Ct);
        list.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Unknown_channel_returns_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var create = await Client.PostAsJsonAsync($"/api/channels/{Guid.NewGuid()}/posts", new CreatePostRequest("Ghost", "Body", []), Ct);
        create.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(create)).Code.ShouldBe("ChannelNotFound");

        var list = await Client.GetAsync($"/api/channels/{Guid.NewGuid()}/posts", Ct);
        list.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Attaching_foreign_file_is_forbidden()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("PostForeign");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);

        var foreign = await UploadAsync(Client, "owner.txt", "text/plain", [1, 2]);

        var response = await memberClient.PostAsJsonAsync(
            $"/api/channels/{channel.Id}/posts",
            new CreatePostRequest("Steal", "Body", [foreign.Id]),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(response)).Code.ShouldBe("FileNotOwned");

        var metadata = await Client.GetAsync($"/api/files/{foreign.Id}/metadata", Ct);
        (await metadata.Content.ReadFromJsonAsync<FileDto>(Ct))!.IsAttached.ShouldBeFalse();
    }

    [Fact]
    public async Task Attaching_file_twice_returns_conflict()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("PostTwice");
        var file = await UploadAsync(Client, "once.txt", "text/plain", [1]);

        var first = await Client.PostAsJsonAsync($"/api/channels/{channel.Id}/posts", new CreatePostRequest("First", "Body", [file.Id]), Ct);
        first.StatusCode.ShouldBe(HttpStatusCode.Created);

        var second = await Client.PostAsJsonAsync($"/api/channels/{channel.Id}/posts", new CreatePostRequest("Second", "Body", [file.Id]), Ct);

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadErrorAsync(second)).Code.ShouldBe("FileAlreadyAttached");
    }

    [Fact]
    public async Task More_than_ten_file_ids_returns_validation_error()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("PostTooMany");

        var fileIds = Enumerable.Range(0, 11).Select(_ => Guid.NewGuid()).ToList();

        var response = await Client.PostAsJsonAsync($"/api/channels/{channel.Id}/posts", new CreatePostRequest("Many", "Body", fileIds), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadErrorAsync(response)).Code.ShouldBe("Validation");
    }

    [Fact]
    public async Task Author_updates_post()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("PostEdit");
        var post = await CreatePostAsync(channel.Id, "Before", "Old body");

        var response = await Client.PutAsJsonAsync($"/api/posts/{post.Id}", new UpdatePostRequest("After", "New body", []), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<PostDto>(Ct);
        updated!.Title.ShouldBe("After");
        updated.Content.ShouldBe("New body");
        updated.CreatedAtUtc.ShouldBe(post.CreatedAtUtc);
        updated.UpdatedAtUtc.ShouldBeGreaterThanOrEqualTo(post.CreatedAtUtc);
    }

    [Fact]
    public async Task Update_replaces_attachments_when_file_ids_supplied()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("PostReplace");
        var original = await UploadAsync(Client, "original.txt", "text/plain", [1]);
        var replacement = await UploadAsync(Client, "replacement.txt", "text/plain", [2]);
        var post = await CreatePostAsync(channel.Id, "Post", "Body", original.Id);

        var response = await Client.PutAsJsonAsync($"/api/posts/{post.Id}", new UpdatePostRequest("Post", "Body", [replacement.Id]), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await response.Content.ReadFromJsonAsync<PostDto>(Ct);
        updated!.Files.ShouldHaveSingleItem().Id.ShouldBe(replacement.Id);

        var detached = await Client.GetAsync($"/api/files/{original.Id}/metadata", Ct);
        (await detached.Content.ReadFromJsonAsync<FileDto>(Ct))!.IsAttached.ShouldBeFalse();
    }

    [Fact]
    public async Task Other_member_cannot_update_but_owner_can()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("PostPerms");
        var post = await CreatePostAsync(channel.Id, "Owned", "Body");

        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);

        var denied = await memberClient.PutAsJsonAsync($"/api/posts/{post.Id}", new UpdatePostRequest("Hijack", "Body", []), Ct);
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var allowed = await Client.PutAsJsonAsync($"/api/posts/{post.Id}", new UpdatePostRequest("Owner edit", "Body", []), Ct);
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Author_deletes_post_and_files_are_removed()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("PostDelete");
        var file = await UploadAsync(Client, "gone.txt", "text/plain", [1]);
        var post = await CreatePostAsync(channel.Id, "Doomed", "Body", file.Id);
        var storedBefore = Directory.GetFiles(Factory.UploadRoot, "*.txt", SearchOption.AllDirectories).Length;

        var delete = await Client.DeleteAsync($"/api/posts/{post.Id}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var get = await Client.GetAsync($"/api/posts/{post.Id}", Ct);
        get.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(get)).Code.ShouldBe("PostNotFound");

        var metadata = await Client.GetAsync($"/api/files/{file.Id}/metadata", Ct);
        metadata.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        Directory.GetFiles(Factory.UploadRoot, "*.txt", SearchOption.AllDirectories).Length.ShouldBe(storedBefore - 1);
    }

    [Fact]
    public async Task Other_member_cannot_delete_but_admin_can()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("PostDeletePerms");
        var post = await CreatePostAsync(channel.Id, "Protected", "Body");

        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);

        var denied = await memberClient.DeleteAsync($"/api/posts/{post.Id}", Ct);
        denied.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var admin = await TestData.RegisterAdminAsync(Client, Factory, "posts-admin@example.com", Ct);
        var adminClient = ClientFor(admin);

        var allowed = await adminClient.DeleteAsync($"/api/posts/{post.Id}", Ct);
        allowed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task List_is_newest_first_and_paged()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("PostList");
        var first = await CreatePostAsync(channel.Id, "First", "Body");
        var second = await CreatePostAsync(channel.Id, "Second", "Body");
        var third = await CreatePostAsync(channel.Id, "Third", "Body");

        var page = await Client.GetFromJsonAsync<PagedResult<PostDto>>($"/api/channels/{channel.Id}/posts", Ct);

        page!.TotalCount.ShouldBe(3);
        page.Items.Select(p => p.Id).ShouldBe([third.Id, second.Id, first.Id]);

        var paged = await Client.GetFromJsonAsync<PagedResult<PostDto>>($"/api/channels/{channel.Id}/posts?page=2&pageSize=2", Ct);

        paged!.TotalCount.ShouldBe(3);
        paged.TotalPages.ShouldBe(2);
        paged.Items.ShouldHaveSingleItem().Id.ShouldBe(first.Id);
    }

    [Fact]
    public async Task Empty_title_returns_validation_error()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("PostInvalid");

        var response = await Client.PostAsJsonAsync($"/api/channels/{channel.Id}/posts", new CreatePostRequest("", "Body", []), Ct);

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

    private async Task<PostDto> CreatePostAsync(Guid channelId, string title, string content, params Guid[] fileIds)
    {
        var response = await Client.PostAsJsonAsync($"/api/channels/{channelId}/posts", new CreatePostRequest(title, content, fileIds), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PostDto>(Ct))!;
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
