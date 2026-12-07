using RuTeams.Domain.Common;
using RuTeams.Domain.Enums;

namespace RuTeams.Domain.Entities;

public sealed class AssignmentSubmission : Entity
{
    private AssignmentSubmission() { }

    public Guid AssignmentId { get; private set; }
    public Guid StudentId { get; private set; }
    public SubmissionStatus Status { get; private set; }
    public SubmissionStatus? StatusBeforeReview { get; private set; }
    public string Comment { get; private set; } = "";
    public DateTime SubmittedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public int? Grade { get; private set; }
    public string? ReviewComment { get; private set; }
    public DateTime? ReviewedAtUtc { get; private set; }

    public Assignment Assignment { get; private set; } = null!;
    public User Student { get; private set; } = null!;
    public ICollection<StoredFile> Files { get; private set; } = [];

    public bool CanSubmit => Status is SubmissionStatus.NeedsRevision or SubmissionStatus.Completed;
    public bool CanWithdraw => Status == SubmissionStatus.OnReview;
    public bool CanReview => Status == SubmissionStatus.OnReview;

    public static AssignmentSubmission Create(Guid assignmentId, Guid studentId, string comment, DateTime utcNow) =>
        new()
        {
            AssignmentId = assignmentId,
            StudentId = studentId,
            Status = SubmissionStatus.OnReview,
            StatusBeforeReview = SubmissionStatus.NotStarted,
            Comment = comment,
            SubmittedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };

    public bool TrySubmit(string comment, DateTime utcNow)
    {
        if (!CanSubmit)
            return false;

        StatusBeforeReview = Status;
        Status = SubmissionStatus.OnReview;
        Comment = comment;
        UpdatedAtUtc = utcNow;
        return true;
    }

    public bool TryWithdraw(DateTime utcNow)
    {
        if (!CanWithdraw || StatusBeforeReview is null)
            return false;

        Status = StatusBeforeReview.Value;
        StatusBeforeReview = null;
        UpdatedAtUtc = utcNow;
        return true;
    }

    public bool TryGrade(int grade, string? reviewComment, DateTime utcNow)
    {
        if (!CanReview || grade is < 1 or > 5)
            return false;

        Status = SubmissionStatus.Completed;
        Grade = grade;
        ReviewComment = reviewComment ?? ReviewComment;
        ReviewedAtUtc = utcNow;
        StatusBeforeReview = null;
        return true;
    }

    public bool TryReturnForRevision(string reviewComment, DateTime utcNow)
    {
        if (!CanReview || string.IsNullOrWhiteSpace(reviewComment))
            return false;

        Status = SubmissionStatus.NeedsRevision;
        Grade = null;
        ReviewComment = reviewComment;
        ReviewedAtUtc = utcNow;
        StatusBeforeReview = null;
        return true;
    }
}