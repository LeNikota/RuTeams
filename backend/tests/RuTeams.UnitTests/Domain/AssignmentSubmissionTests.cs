using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;
using Shouldly;
using Xunit;

namespace RuTeams.UnitTests.Domain;

public sealed class AssignmentSubmissionTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(SubmissionStatus.NeedsRevision)]
    [InlineData(SubmissionStatus.Completed)]
    public void Submit_from_resubmittable_status_sets_status_before_review(SubmissionStatus prior)
    {
        var submission = SubmissionIn(prior);

        submission.TrySubmit("again", Now.AddHours(1)).ShouldBeTrue();

        submission.Status.ShouldBe(SubmissionStatus.OnReview);
        submission.StatusBeforeReview.ShouldBe(prior);
        submission.Comment.ShouldBe("again");
        submission.UpdatedAtUtc.ShouldBe(Now.AddHours(1));
    }

    [Fact]
    public void Submit_from_on_review_is_rejected()
    {
        var submission = AssignmentSubmission.Create(Guid.NewGuid(), Guid.NewGuid(), "first", Now);

        submission.TrySubmit("again", Now.AddHours(1)).ShouldBeFalse();
        submission.Status.ShouldBe(SubmissionStatus.OnReview);
        submission.Comment.ShouldBe("first");
    }

    [Theory]
    [InlineData(SubmissionStatus.NeedsRevision)]
    [InlineData(SubmissionStatus.Completed)]
    public void Withdraw_restores_the_previous_status(SubmissionStatus prior)
    {
        var submission = SubmissionIn(prior);
        submission.TrySubmit("again", Now.AddHours(1));

        submission.TryWithdraw(Now.AddHours(2)).ShouldBeTrue();

        submission.Status.ShouldBe(prior);
        submission.StatusBeforeReview.ShouldBeNull();
        submission.UpdatedAtUtc.ShouldBe(Now.AddHours(2));
    }

    [Fact]
    public void Withdraw_from_non_on_review_is_rejected()
    {
        var submission = SubmissionIn(SubmissionStatus.Completed);

        submission.TryWithdraw(Now.AddHours(1)).ShouldBeFalse();
        submission.Status.ShouldBe(SubmissionStatus.Completed);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void Grade_within_bounds_completes_the_submission(int grade)
    {
        var submission = AssignmentSubmission.Create(Guid.NewGuid(), Guid.NewGuid(), "work", Now);

        submission.TryGrade(grade, "good", Now.AddHours(1)).ShouldBeTrue();

        submission.Status.ShouldBe(SubmissionStatus.Completed);
        submission.Grade.ShouldBe(grade);
        submission.ReviewComment.ShouldBe("good");
        submission.ReviewedAtUtc.ShouldBe(Now.AddHours(1));
        submission.StatusBeforeReview.ShouldBeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Grade_outside_bounds_is_rejected(int grade)
    {
        var submission = AssignmentSubmission.Create(Guid.NewGuid(), Guid.NewGuid(), "work", Now);

        submission.TryGrade(grade, "bad", Now.AddHours(1)).ShouldBeFalse();
        submission.Status.ShouldBe(SubmissionStatus.OnReview);
        submission.Grade.ShouldBeNull();
    }

    [Fact]
    public void Grade_without_comment_keeps_the_previous_review_comment()
    {
        var submission = AssignmentSubmission.Create(Guid.NewGuid(), Guid.NewGuid(), "work", Now);
        submission.TryGrade(2, "first", Now.AddHours(1));
        submission.TrySubmit("again", Now.AddHours(2));

        submission.TryGrade(4, null, Now.AddHours(3)).ShouldBeTrue();

        submission.Grade.ShouldBe(4);
        submission.ReviewComment.ShouldBe("first");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Return_for_revision_requires_a_comment(string comment)
    {
        var submission = AssignmentSubmission.Create(Guid.NewGuid(), Guid.NewGuid(), "work", Now);

        submission.TryReturnForRevision(comment, Now.AddHours(1)).ShouldBeFalse();
        submission.Status.ShouldBe(SubmissionStatus.OnReview);
    }

    [Fact]
    public void Return_for_revision_clears_the_grade()
    {
        var submission = AssignmentSubmission.Create(Guid.NewGuid(), Guid.NewGuid(), "work", Now);
        submission.TryGrade(3, "ok", Now.AddHours(1));
        submission.TrySubmit("again", Now.AddHours(2));

        submission.TryReturnForRevision("fix it", Now.AddHours(3)).ShouldBeTrue();

        submission.Status.ShouldBe(SubmissionStatus.NeedsRevision);
        submission.Grade.ShouldBeNull();
        submission.ReviewComment.ShouldBe("fix it");
        submission.ReviewedAtUtc.ShouldBe(Now.AddHours(3));
    }

    private static AssignmentSubmission SubmissionIn(SubmissionStatus status)
    {
        var submission = AssignmentSubmission.Create(Guid.NewGuid(), Guid.NewGuid(), "work", Now);

        if (status == SubmissionStatus.Completed)
            submission.TryGrade(5, "done", Now.AddMinutes(1));
        else if (status == SubmissionStatus.NeedsRevision)
            submission.TryReturnForRevision("fix", Now.AddMinutes(1));

        submission.Status.ShouldBe(status);
        return submission;
    }
}
