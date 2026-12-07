using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RuTeams.Api.Infrastructure;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Assignments;
using RuTeams.Application.Contracts.Auth;
using RuTeams.Application.Contracts.Channels;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Submissions;
using RuTeams.Application.Contracts.Teams;
using RuTeams.Domain.Entities;
using RuTeams.Infrastructure.Persistence;
using RuTeams.IntegrationTests.Infrastructure;
using Shouldly;

namespace RuTeams.IntegrationTests.Assignments;

public sealed class SubmissionLifecycleTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task First_submission_moves_to_on_review()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("SubmitFirst");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay", DateTime.UtcNow.AddDays(1));
        var memberClient = await JoinAsync(team, await RegisterAsync());
        var file = await UploadAsync(memberClient, "answer.pdf", [1, 2, 3]);

        var response = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("my answer", [file.Id]),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var submission = await response.Content.ReadFromJsonAsync<SubmissionDto>(Ct);
        submission!.AssignmentId.ShouldBe(assignment.Id);
        submission.Status.ShouldBe("OnReview");
        submission.StatusBeforeReview.ShouldBe("NotStarted");
        submission.Comment.ShouldBe("my answer");
        submission.Files.ShouldHaveSingleItem().Id.ShouldBe(file.Id);
        submission.IsLate.ShouldBeFalse();
        submission.Grade.ShouldBeNull();
    }

    [Fact]
    public async Task Submission_after_the_deadline_is_flagged_late()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("SubmitLate");
        var assignment = await CreateAssignmentAsync(channel.Id, "Late work", DateTime.UtcNow.AddDays(-1));
        var memberClient = await JoinAsync(team, await RegisterAsync());

        var response = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("late", []),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<SubmissionDto>(Ct))!.IsLate.ShouldBeTrue();
    }

    [Fact]
    public async Task Resubmitting_while_on_review_conflicts()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("SubmitTwice");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var memberClient = await JoinAsync(team, await RegisterAsync());

        var first = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);
        first.EnsureSuccessStatusCode();

        var second = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("second", []),
            Ct);

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadErrorAsync(second)).Code.ShouldBe("InvalidStatusTransition");
    }

    [Fact]
    public async Task Withdrawing_the_first_submission_returns_to_not_started_and_removes_files()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("WithdrawFirst");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var memberClient = await JoinAsync(team, await RegisterAsync());
        var file = await UploadAsync(memberClient, "draft.pdf", [4]);
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("draft", [file.Id]),
            Ct);

        var response = await memberClient.DeleteAsync($"/api/assignments/{assignment.Id}/submissions/me", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var submission = await response.Content.ReadFromJsonAsync<SubmissionDto>(Ct);
        submission!.Status.ShouldBe("NotStarted");
        submission.Files.ShouldBeEmpty();
        submission.SubmittedAtUtc.ShouldBe(default);

        var mine = await memberClient.GetFromJsonAsync<SubmissionDto>($"/api/assignments/{assignment.Id}/submissions/me", Ct);
        mine!.Status.ShouldBe("NotStarted");

        var metadata = await memberClient.GetAsync($"/api/files/{file.Id}/metadata", Ct);
        metadata.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Completed_submission_resubmits_then_withdraws_back_to_completed_with_grade()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("ResubmitCompleted");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);
        await GradeAsync(assignment.Id, member.User.Id, 4, "solid");

        var resubmit = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("second", []),
            Ct);

        resubmit.StatusCode.ShouldBe(HttpStatusCode.OK);
        var onReview = await resubmit.Content.ReadFromJsonAsync<SubmissionDto>(Ct);
        onReview!.Status.ShouldBe("OnReview");
        onReview.StatusBeforeReview.ShouldBe("Completed");
        onReview.Grade.ShouldBe(4);

        var withdraw = await memberClient.DeleteAsync($"/api/assignments/{assignment.Id}/submissions/me", Ct);

        withdraw.StatusCode.ShouldBe(HttpStatusCode.OK);
        var restored = await withdraw.Content.ReadFromJsonAsync<SubmissionDto>(Ct);
        restored!.Status.ShouldBe("Completed");
        restored.StatusBeforeReview.ShouldBeNull();
        restored.Grade.ShouldBe(4);
        restored.ReviewComment.ShouldBe("solid");
    }

    [Fact]
    public async Task Needs_revision_submission_resubmits_then_withdraws_back_to_needs_revision()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("ResubmitRevision");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);
        await ReturnAsync(assignment.Id, member.User.Id, "redo");

        var resubmit = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("second", []),
            Ct);

        (await resubmit.Content.ReadFromJsonAsync<SubmissionDto>(Ct))!.StatusBeforeReview.ShouldBe("NeedsRevision");

        var withdraw = await memberClient.DeleteAsync($"/api/assignments/{assignment.Id}/submissions/me", Ct);

        withdraw.StatusCode.ShouldBe(HttpStatusCode.OK);
        var restored = await withdraw.Content.ReadFromJsonAsync<SubmissionDto>(Ct);
        restored!.Status.ShouldBe("NeedsRevision");
        restored.ReviewComment.ShouldBe("redo");
    }

    [Fact]
    public async Task Withdraw_without_a_submission_returns_not_found()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("WithdrawNone");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var memberClient = await JoinAsync(team, await RegisterAsync());

        var response = await memberClient.DeleteAsync($"/api/assignments/{assignment.Id}/submissions/me", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(response)).Code.ShouldBe("SubmissionNotFound");
    }

    [Fact]
    public async Task My_submission_is_not_started_before_submitting()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("MineNotStarted");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var memberClient = await JoinAsync(team, await RegisterAsync());

        var response = await memberClient.GetAsync($"/api/assignments/{assignment.Id}/submissions/me", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var submission = await response.Content.ReadFromJsonAsync<SubmissionDto>(Ct);
        submission!.Status.ShouldBe("NotStarted");
        submission.Files.ShouldBeEmpty();
        submission.Comment.ShouldBe("");
        submission.IsLate.ShouldBeFalse();
    }

    [Fact]
    public async Task Non_member_cannot_submit_and_unknown_assignment_is_not_found()
    {
        await ResetAsync();
        AuthenticateAs(await RegisterAsync());
        var (_, channel) = await SetupAsync("SubmitDenied");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");

        AuthenticateAs(await RegisterAsync());

        var submit = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("sneaky", []),
            Ct);
        submit.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(submit)).Code.ShouldBe("NotTeamMember");

        var unknown = await Client.PostAsJsonAsync(
            $"/api/assignments/{Guid.NewGuid()}/submissions",
            new SubmitAssignmentRequest("ghost", []),
            Ct);
        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(unknown)).Code.ShouldBe("AssignmentNotFound");

        var mine = await Client.GetAsync($"/api/assignments/{assignment.Id}/submissions/me", Ct);
        mine.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var withdraw = await Client.DeleteAsync($"/api/assignments/{assignment.Id}/submissions/me", Ct);
        withdraw.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Submitting_with_someone_elses_file_is_forbidden()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("SubmitForeignFile");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var ownerFile = await UploadAsync(Client, "owner.pdf", [9]);
        var memberClient = await JoinAsync(team, await RegisterAsync());

        var response = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("stolen", [ownerFile.Id]),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(response)).Code.ShouldBe("FileNotOwned");
    }

    [Fact]
    public async Task Owner_grades_a_submission_and_it_becomes_completed()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("GradeHappy");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);

        var response = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/grade",
            new GradeSubmissionRequest(5, "excellent"),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var submission = await response.Content.ReadFromJsonAsync<SubmissionDto>(Ct);
        submission!.Status.ShouldBe("Completed");
        submission.Grade.ShouldBe(5);
        submission.ReviewComment.ShouldBe("excellent");
        submission.StatusBeforeReview.ShouldBeNull();
        submission.ReviewedAtUtc.ShouldNotBeNull();

        var mine = await memberClient.GetFromJsonAsync<SubmissionDto>($"/api/assignments/{assignment.Id}/submissions/me", Ct);
        mine!.Status.ShouldBe("Completed");
        mine.Grade.ShouldBe(5);
    }

    [Fact]
    public async Task Grading_keeps_the_previous_review_comment_when_none_is_supplied()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("GradeKeepComment");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);
        await ReturnAsync(assignment.Id, member.User.Id, "needs work");
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("second", []),
            Ct);

        var response = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/grade",
            new GradeSubmissionRequest(3, null),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var submission = await response.Content.ReadFromJsonAsync<SubmissionDto>(Ct);
        submission!.Status.ShouldBe("Completed");
        submission.Grade.ShouldBe(3);
        submission.ReviewComment.ShouldBe("needs work");
    }

    [Fact]
    public async Task Member_cannot_grade_or_list_submissions()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("GradeDenied");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);

        var grade = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/grade",
            new GradeSubmissionRequest(4, null),
            Ct);
        grade.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(grade)).Code.ShouldBe("NotTeamOwner");

        var ret = await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/return",
            new ReturnForRevisionRequest("again"),
            Ct);
        ret.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var list = await memberClient.GetAsync($"/api/assignments/{assignment.Id}/submissions", Ct);
        list.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Grade_out_of_range_is_rejected_by_validation()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("GradeRange");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);

        var response = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/grade",
            new GradeSubmissionRequest(6, null),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var error = await ReadErrorAsync(response);
        error.Code.ShouldBe("Validation");
        error.Errors!.ShouldContainKey("grade");
    }

    [Fact]
    public async Task Owner_cannot_grade_own_submission_but_admin_can()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("GradeSelf");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("own", []),
            Ct);

        var own = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{owner.User.Id}/grade",
            new GradeSubmissionRequest(4, null),
            Ct);
        own.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await ReadErrorAsync(own)).Code.ShouldBe("CannotGradeOwnSubmission");

        await TestData.PromoteToAdminAsync(Factory, owner.User.Id, Ct);
        var admin = await TestData.LoginAsync(Client, owner.User.Email, TestData.Password, Ct);
        AuthenticateAs(admin);

        var byAdmin = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{owner.User.Id}/grade",
            new GradeSubmissionRequest(4, null),
            Ct);

        byAdmin.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await byAdmin.Content.ReadFromJsonAsync<SubmissionDto>(Ct))!.Grade.ShouldBe(4);
    }

    [Fact]
    public async Task Grading_a_missing_submission_is_not_found()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("GradeMissing");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        await JoinAsync(team, await RegisterAsync());

        var response = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{Guid.NewGuid()}/grade",
            new GradeSubmissionRequest(4, null),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadErrorAsync(response)).Code.ShouldBe("SubmissionNotFound");
    }

    [Fact]
    public async Task Returning_for_revision_requires_a_comment_and_notifies_the_student()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("ReturnRevision");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);

        var empty = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/return",
            new ReturnForRevisionRequest(""),
            Ct);
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadErrorAsync(empty)).Errors!.ShouldContainKey("comment");

        var response = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/return",
            new ReturnForRevisionRequest("please redo"),
            Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var submission = await response.Content.ReadFromJsonAsync<SubmissionDto>(Ct);
        submission!.Status.ShouldBe("NeedsRevision");
        submission.ReviewComment.ShouldBe("please redo");
        submission.Grade.ShouldBeNull();

        var mine = await memberClient.GetFromJsonAsync<SubmissionDto>($"/api/assignments/{assignment.Id}/submissions/me", Ct);
        mine!.Status.ShouldBe("NeedsRevision");
        mine.ReviewComment.ShouldBe("please redo");
    }

    [Fact]
    public async Task Owner_lists_submissions_newest_first_and_filters_by_status()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("ListSubmissions");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var first = await RegisterAsync();
        var second = await RegisterAsync();
        var firstClient = await JoinAsync(team, first);
        var secondClient = await JoinAsync(team, second);
        await firstClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);
        await secondClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("second", []),
            Ct);
        await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{first.User.Id}/grade",
            new GradeSubmissionRequest(5, "great"),
            Ct);

        var all = await Client.GetFromJsonAsync<PagedResult<SubmissionDto>>(
            $"/api/assignments/{assignment.Id}/submissions",
            Ct);
        all!.TotalCount.ShouldBe(2);
        all.Items.Select(s => s.Student.Id).ShouldBe([second.User.Id, first.User.Id]);
        all.Items[1].Status.ShouldBe("Completed");

        var completed = await Client.GetFromJsonAsync<PagedResult<SubmissionDto>>(
            $"/api/assignments/{assignment.Id}/submissions?status=Completed",
            Ct);
        completed!.TotalCount.ShouldBe(1);
        completed.Items.ShouldHaveSingleItem().Student.Id.ShouldBe(first.User.Id);

        var onReview = await Client.GetFromJsonAsync<PagedResult<SubmissionDto>>(
            $"/api/assignments/{assignment.Id}/submissions?status=OnReview",
            Ct);
        onReview!.Items.ShouldHaveSingleItem().Student.Id.ShouldBe(second.User.Id);

        var paged = await Client.GetFromJsonAsync<PagedResult<SubmissionDto>>(
            $"/api/assignments/{assignment.Id}/submissions?page=2&pageSize=1",
            Ct);
        paged!.Items.ShouldHaveSingleItem().Student.Id.ShouldBe(first.User.Id);

        var resubmitted = await firstClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("again", []),
            Ct);
        resubmitted.EnsureSuccessStatusCode();

        var nowOnReview = await Client.GetFromJsonAsync<PagedResult<SubmissionDto>>(
            $"/api/assignments/{assignment.Id}/submissions?status=OnReview",
            Ct);
        nowOnReview!.Items.Select(s => s.Student.Id).ShouldBe([first.User.Id, second.User.Id]);
    }

    [Fact]
    public async Task Reviewing_a_submission_that_is_not_on_review_conflicts()
    {
        await ResetAsync();
        var owner = await RegisterAsync();
        AuthenticateAs(owner);
        var (team, channel) = await SetupAsync("ReviewConflict");
        var assignment = await CreateAssignmentAsync(channel.Id, "Essay");
        var member = await RegisterAsync();
        var memberClient = await JoinAsync(team, member);
        await memberClient.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions",
            new SubmitAssignmentRequest("first", []),
            Ct);
        await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/grade",
            new GradeSubmissionRequest(4, null),
            Ct);

        var grade = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/grade",
            new GradeSubmissionRequest(3, null),
            Ct);
        grade.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadErrorAsync(grade)).Code.ShouldBe("InvalidStatusTransition");

        var ret = await Client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/submissions/{member.User.Id}/return",
            new ReturnForRevisionRequest("redo"),
            Ct);
        ret.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    private Task GradeAsync(Guid assignmentId, Guid studentId, int grade, string comment) =>
        UpdateSubmissionAsync(assignmentId, studentId, s => s.TryGrade(grade, comment, DateTime.UtcNow).ShouldBeTrue());

    private Task ReturnAsync(Guid assignmentId, Guid studentId, string comment) =>
        UpdateSubmissionAsync(assignmentId, studentId, s => s.TryReturnForRevision(comment, DateTime.UtcNow).ShouldBeTrue());

    private async Task UpdateSubmissionAsync(Guid assignmentId, Guid studentId, Action<AssignmentSubmission> update)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var submission = await db.AssignmentSubmissions
            .FirstAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, Ct);
        update(submission);
        await db.SaveChangesAsync(Ct);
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

    private async Task<AssignmentDto> CreateAssignmentAsync(Guid channelId, string title, DateTime? deadlineUtc = null)
    {
        var response = await Client.PostAsJsonAsync(
            $"/api/channels/{channelId}/assignments",
            new CreateAssignmentRequest(title, "Body", deadlineUtc, []),
            Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AssignmentDto>(Ct))!;
    }

    private async Task<HttpClient> JoinAsync(TeamDto team, AuthResponse member)
    {
        var client = ClientFor(member);
        var join = await client.PostAsJsonAsync("/api/teams/join", new JoinTeamRequest(team.InviteCode!), Ct);
        join.EnsureSuccessStatusCode();
        return client;
    }

    private async Task<FileDto> UploadAsync(HttpClient client, string fileName, byte[] content)
    {
        var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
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
