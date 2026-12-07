using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Submissions;
using RuTeams.Application.Contracts.Users;
using RuTeams.Application.Files;
using RuTeams.Application.Security;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Services.Submissions;

public sealed class SubmissionService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    ITeamAccessService access,
    IFileAttachmentService attachments,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ISubmissionService
{
    public async Task<Result<SubmissionDto>> GetMineAsync(Guid assignmentId, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<SubmissionDto>(Errors.Unauthorized());

        var teamId = await access.GetAssignmentTeamIdAsync(assignmentId, ct);

        if (teamId is null)
            return Result.Failure<SubmissionDto>(Errors.AssignmentNotFound());

        if (!await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<SubmissionDto>(Errors.NotTeamMember());

        var submission = await FindAsync(assignmentId, userId, ct);

        return Result.Success(submission ?? await NotStartedAsync(assignmentId, userId, ct));
    }

    public async Task<Result<PagedResult<SubmissionDto>>> ListAsync(Guid assignmentId, int page, int pageSize, SubmissionStatus? status, CancellationToken ct)
    {
        var teamId = await access.GetAssignmentTeamIdAsync(assignmentId, ct);

        if (teamId is null)
            return Result.Failure<PagedResult<SubmissionDto>>(Errors.AssignmentNotFound());

        if (!await access.IsOwnerAsync(teamId.Value, ct))
            return Result.Failure<PagedResult<SubmissionDto>>(Errors.NotTeamOwner());

        var rows = await db.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.AssignmentId == assignmentId && (status == null || s.Status == status))
            .OrderByDescending(s => s.UpdatedAtUtc)
            .ThenByDescending(s => s.Id)
            .Select(SubmissionRow.Projection)
            .ToPagedResultAsync(page, pageSize, ct);

        return Result.Success(new PagedResult<SubmissionDto>(
            rows.Items.Select(ToDto).ToList(),
            rows.Page,
            rows.PageSize,
            rows.TotalCount));
    }

    public async Task<Result<SubmissionDto>> SubmitAsync(Guid assignmentId, SubmitAssignmentRequest request, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<SubmissionDto>(Errors.Unauthorized());

        var teamId = await access.GetAssignmentTeamIdAsync(assignmentId, ct);

        if (teamId is null)
            return Result.Failure<SubmissionDto>(Errors.AssignmentNotFound());

        if (!await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<SubmissionDto>(Errors.NotTeamMember());

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var fileIds = request.FileIds ?? [];
        var submission = await db.AssignmentSubmissions
            .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == userId, ct);

        if (submission is null)
        {
            var created = AssignmentSubmission.Create(assignmentId, userId, request.Comment, now);
            var attached = await attachments.AttachAsync(FileOwnerType.Submission, created.Id, fileIds, ct);

            if (attached.IsFailure)
                return Result.Failure<SubmissionDto>(attached.Error!);

            db.AssignmentSubmissions.Add(created);
            await unitOfWork.SaveChangesAsync(ct);

            return Result.Success((await FindAsync(assignmentId, userId, ct))!);
        }

        if (!submission.TrySubmit(request.Comment, now))
            return Result.Failure<SubmissionDto>(Errors.InvalidStatusTransition());

        if (fileIds.Count > 0)
        {
            var replaced = await attachments.ReplaceAsync(FileOwnerType.Submission, submission.Id, fileIds, ct);

            if (replaced.IsFailure)
                return Result.Failure<SubmissionDto>(replaced.Error!);
        }

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(assignmentId, userId, ct))!);
    }

    public async Task<Result<SubmissionDto>> WithdrawAsync(Guid assignmentId, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<SubmissionDto>(Errors.Unauthorized());

        var teamId = await access.GetAssignmentTeamIdAsync(assignmentId, ct);

        if (teamId is null)
            return Result.Failure<SubmissionDto>(Errors.AssignmentNotFound());

        if (!await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<SubmissionDto>(Errors.NotTeamMember());

        var submission = await db.AssignmentSubmissions
            .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == userId, ct);

        if (submission is null)
            return Result.Failure<SubmissionDto>(Errors.SubmissionNotFound());

        if (submission.StatusBeforeReview is null or SubmissionStatus.NotStarted)
        {
            var files = await db.StoredFiles.Where(f => f.SubmissionId == submission.Id).ToListAsync(ct);

            db.AssignmentSubmissions.Remove(submission);
            await unitOfWork.SaveChangesAsync(ct);
            await attachments.DeletePhysicalAsync(files, ct);

            return Result.Success(await NotStartedAsync(assignmentId, userId, ct));
        }

        if (!submission.TryWithdraw(timeProvider.GetUtcNow().UtcDateTime))
            return Result.Failure<SubmissionDto>(Errors.InvalidStatusTransition());

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(assignmentId, userId, ct))!);
    }

    public async Task<Result<SubmissionDto>> GradeAsync(Guid assignmentId, Guid studentId, GradeSubmissionRequest request, CancellationToken ct)
    {
        var review = await ResolveReviewAsync(assignmentId, studentId, ct);

        if (review.IsFailure)
            return Result.Failure<SubmissionDto>(review.Error!);

        var submission = review.Value;

        if (submission.StudentId == currentUser.UserId && !currentUser.IsAdmin)
            return Result.Failure<SubmissionDto>(Errors.CannotGradeOwnSubmission());

        if (!submission.TryGrade(request.Grade, request.Comment, timeProvider.GetUtcNow().UtcDateTime))
            return Result.Failure<SubmissionDto>(Errors.InvalidStatusTransition());

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(assignmentId, studentId, ct))!);
    }

    public async Task<Result<SubmissionDto>> ReturnForRevisionAsync(Guid assignmentId, Guid studentId, ReturnForRevisionRequest request, CancellationToken ct)
    {
        var review = await ResolveReviewAsync(assignmentId, studentId, ct);

        if (review.IsFailure)
            return Result.Failure<SubmissionDto>(review.Error!);

        if (!review.Value.TryReturnForRevision(request.Comment, timeProvider.GetUtcNow().UtcDateTime))
            return Result.Failure<SubmissionDto>(Errors.InvalidStatusTransition());

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(assignmentId, studentId, ct))!);
    }

    private async Task<Result<AssignmentSubmission>> ResolveReviewAsync(Guid assignmentId, Guid studentId, CancellationToken ct)
    {
        var teamId = await access.GetAssignmentTeamIdAsync(assignmentId, ct);

        if (teamId is null)
            return Result.Failure<AssignmentSubmission>(Errors.AssignmentNotFound());

        if (!await access.IsOwnerAsync(teamId.Value, ct))
            return Result.Failure<AssignmentSubmission>(Errors.NotTeamOwner());

        var submission = await db.AssignmentSubmissions
            .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == studentId, ct);

        return submission is null
            ? Result.Failure<AssignmentSubmission>(Errors.SubmissionNotFound())
            : Result.Success(submission);
    }

    private async Task<SubmissionDto> NotStartedAsync(Guid assignmentId, Guid userId, CancellationToken ct)
    {
        var student = await db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserSummaryDto(u.Id, u.DisplayName, u.Email))
            .FirstAsync(ct);

        return new SubmissionDto(
            assignmentId,
            student,
            nameof(SubmissionStatus.NotStarted),
            null,
            "",
            [],
            default,
            null,
            null,
            null,
            false);
    }

    private async Task<SubmissionDto?> FindAsync(Guid assignmentId, Guid studentId, CancellationToken ct)
    {
        var row = await db.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.AssignmentId == assignmentId && s.StudentId == studentId)
            .Select(SubmissionRow.Projection)
            .FirstOrDefaultAsync(ct);

        return row is null ? null : ToDto(row);
    }

    private static SubmissionDto ToDto(SubmissionRow row) =>
        new(
            row.AssignmentId,
            row.Student,
            row.Status.ToString(),
            row.StatusBeforeReview?.ToString(),
            row.Comment,
            row.Files,
            row.SubmittedAtUtc,
            row.Grade,
            row.ReviewComment,
            row.ReviewedAtUtc,
            row.DeadlineUtc is not null && row.SubmittedAtUtc > row.DeadlineUtc);

    private sealed record SubmissionRow(
        Guid AssignmentId,
        UserSummaryDto Student,
        SubmissionStatus Status,
        SubmissionStatus? StatusBeforeReview,
        string Comment,
        IReadOnlyList<FileDto> Files,
        DateTime SubmittedAtUtc,
        int? Grade,
        string? ReviewComment,
        DateTime? ReviewedAtUtc,
        DateTime? DeadlineUtc)
    {
        public static readonly Expression<Func<AssignmentSubmission, SubmissionRow>> Projection = s => new SubmissionRow(
            s.AssignmentId,
            new UserSummaryDto(s.Student.Id, s.Student.DisplayName, s.Student.Email),
            s.Status,
            s.StatusBeforeReview,
            s.Comment,
            s.Files
                .OrderBy(f => f.CreatedAtUtc)
                .Select(f => new FileDto(f.Id, f.OriginalName, f.ContentType, f.SizeBytes, f.UploadedByUserId, true, f.CreatedAtUtc))
                .ToList(),
            s.SubmittedAtUtc,
            s.Grade,
            s.ReviewComment,
            s.ReviewedAtUtc,
            s.Assignment.DeadlineUtc);
    }
}
