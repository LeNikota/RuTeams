using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Assignments;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Channels;
using RuTeams.Application.Contracts.Comments;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Posts;
using RuTeams.Application.Contracts.Teams;
using RuTeams.IntegrationTests.Infrastructure;
using Shouldly;

namespace RuTeams.IntegrationTests.Comments;

public sealed class CommentsEndpointsTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Member_comments_on_post_with_file()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("CommentPost");
        var post = await CreatePostAsync(channel.Id);
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);
        var file = await UploadAsync(memberClient, "note.txt", "text/plain", "hello"u8.ToArray());

        var response = await memberClient.PostAsJsonAsync(
            $"/api/posts/{post.Id}/comments",
            new CreateCommentRequest("Looks good", [file.Id]),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var comment = await response.Content.ReadFromJsonAsync<CommentDto>(Ct);
        comment!.Content.ShouldBe("Looks good");
        comment.Author.Id.ShouldBe(member.User.Id);
        comment.PostId.ShouldBe(post.Id);
        comment.AssignmentId.ShouldBeNull();
        comment.Files.ShouldHaveSingleItem().Id.ShouldBe(file.Id);
        comment.UpdatedAtUtc.ShouldBe(comment.CreatedAtUtc);
        response.Headers.Location.ShouldNotBeNull();
    }

    [Fact]
    public async Task Member_comments_on_assignment()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("CommentAssignment");
        var assignment = await CreateAssignmentAsync(channel.Id);
        var memberClient = await JoinAsync(team, await RegisterAsync());

        var response = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/comments",
            new CreateCommentRequest("Question about task 2", []),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var comment = await response.Content.ReadFromJsonAsync<CommentDto>(Ct);
        comment!.AssignmentId.ShouldBe(assignment.Id);
        comment.PostId.ShouldBeNull();
    }

    [Fact]
    public async Task Non_member_cannot_comment_or_list()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("CommentClosed");
        var post = await CreatePostAsync(channel.Id);
        var assignment = await CreateAssignmentAsync(channel.Id);

        AuthenticateAs(await RegisterAsync());

        var postComment = await Client.PostAsJsonAsync(
            $"/api/posts/{post.Id}/comments",
            new CreateCommentRequest("Intruder", []),
            Ct);
        postComment.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(postComment)).Code.ShouldBe("NotTeamMember");

        var assignmentComment = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/comments",
            new CreateCommentRequest("Intruder", []),
            Ct);
        assignmentComment.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var list = await Client.GetAsync($"/api/posts/{post.Id}/comments", Ct);
        list.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task List_is_newest_first_and_paged()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("CommentList");
        var post = await CreatePostAsync(channel.Id);
        var first = await CreateCommentAsync(post.Id, "First");
        var second = await CreateCommentAsync(post.Id, "Second");
        var third = await CreateCommentAsync(post.Id, "Third");

        var list = await Client.GetFromJsonAsync<PagedResult<CommentDto>>($"/api/posts/{post.Id}/comments?page=1&pageSize=2", Ct);

        list!.TotalCount.ShouldBe(3);
        list.Items.Select(c => c.Id).ShouldBe([third.Id, second.Id]);

        var postAfter = await Client.GetFromJsonAsync<PostDto>($"/api/posts/{post.Id}", Ct);
        postAfter!.CommentsCount.ShouldBe(3);
        first.Id.ShouldNotBe(second.Id);
    }

    [Fact]
    public async Task Author_edits_own_comment_but_other_member_cannot()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("CommentUpdate");
        var post = await CreatePostAsync(channel.Id);
        var authorClient = await JoinAsync(team, await RegisterAsync());
        var otherClient = await JoinAsync(team, await RegisterAsync());
        var comment = await CreateCommentAsync(post.Id, "Original", authorClient);

        var ownUpdate = await authorClient.PutAsJsonAsync(
            $"/api/comments/{comment.Id}",
            new UpdateCommentRequest("Edited"),
            Ct);
        ownUpdate.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await ownUpdate.Content.ReadFromJsonAsync<CommentDto>(Ct);
        updated!.Content.ShouldBe("Edited");
        updated.UpdatedAtUtc.ShouldNotBe(updated.CreatedAtUtc);

        var otherUpdate = await otherClient.PutAsJsonAsync(
            $"/api/comments/{comment.Id}",
            new UpdateCommentRequest("Hijacked"),
            Ct);
        otherUpdate.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Owner_deletes_another_members_comment()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("CommentDelete");
        var post = await CreatePostAsync(channel.Id);
        var memberClient = await JoinAsync(team, await RegisterAsync());
        var comment = await CreateCommentAsync(post.Id, "Doomed", memberClient);

        var delete = await Client.DeleteAsync($"/api/comments/{comment.Id}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var list = await Client.GetFromJsonAsync<PagedResult<CommentDto>>($"/api/posts/{post.Id}/comments", Ct);
        list!.Items.ShouldNotContain(c => c.Id == comment.Id);
    }

    [Fact]
    public async Task Unknown_parent_returns_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());

        var create = await Client.PostAsJsonAsync(
            $"/api/posts/{Guid.NewGuid()}/comments",
            new CreateCommentRequest("Ghost", []),
            Ct);
        create.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(create)).Code.ShouldBe("PostNotFound");

        var update = await Client.PutAsJsonAsync(
            $"/api/comments/{Guid.NewGuid()}",
            new UpdateCommentRequest("Ghost"),
            Ct);
        update.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(update)).Code.ShouldBe("CommentNotFound");

        var delete = await Client.DeleteAsync($"/api/comments/{Guid.NewGuid()}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Deleting_post_cascades_comments()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("CommentCascade");
        var post = await CreatePostAsync(channel.Id);
        var comment = await CreateCommentAsync(post.Id, "Goes away");

        var delete = await Client.DeleteAsync($"/api/posts/{post.Id}", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var list = await Client.GetAsync($"/api/posts/{post.Id}/comments", Ct);
        list.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var update = await Client.PutAsJsonAsync(
            $"/api/comments/{comment.Id}",
            new UpdateCommentRequest("Still here?"),
            Ct);
        update.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Empty_content_returns_validation_error()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("CommentInvalid");
        var post = await CreatePostAsync(channel.Id);

        var response = await Client.PostAsJsonAsync(
            $"/api/posts/{post.Id}/comments",
            new CreateCommentRequest("", []),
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

    private async Task<PostDto> CreatePostAsync(Guid channelId)
    {
        var response = await Client.PostAsJsonAsync(
            $"/api/channels/{channelId}/posts",
            new CreatePostRequest("Post", "Body", []),
            Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PostDto>(Ct))!;
    }

    private async Task<AssignmentDto> CreateAssignmentAsync(Guid channelId)
    {
        var response = await Client.PostAsJsonAsync(
            $"/api/channels/{channelId}/assignments",
            new CreateAssignmentRequest("Assignment", "Body", null, []),
            Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AssignmentDto>(Ct))!;
    }

    private async Task<CommentDto> CreateCommentAsync(Guid postId, string content, HttpClient? client = null)
    {
        var response = await (client ?? Client).PostAsJsonAsync(
            $"/api/posts/{postId}/comments",
            new CreateCommentRequest(content, []),
            Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CommentDto>(Ct))!;
    }

    private async Task<HttpClient> JoinAsync(TeamDto team, AuthResponse member)
    {
        var client = ClientFor(member);
        var join = await client.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);
        join.EnsureSuccessStatusCode();
        return client;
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