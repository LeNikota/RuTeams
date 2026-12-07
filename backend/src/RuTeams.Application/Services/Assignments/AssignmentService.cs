using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Assignments;
using RuTeams.Application.Contracts.Files;
using RuTeams.Application.Contracts.Users;
using RuTeams.Application.Files;
using RuTeams.Application.Security;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Services.Assignments;

public sealed class AssignmentService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    ITeamAccessService access,
    IFileAttachmentService attachments,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IAssignmentService
{
    public async Task<Result<AssignmentDto>> CreateAsync(Guid channelId, CreateAssignmentRequest request, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<AssignmentDto>(Errors.Unauthorized());

        var teamId = await access.GetChannelTeamIdAsync(channelId, ct);

        if (teamId is null)
            return Result.Failure<AssignmentDto>(Errors.ChannelNotFound());

        if (!await access.IsOwnerAsync(teamId.Value, ct))
            return Result.Failure<AssignmentDto>(Errors.NotTeamOwner());

        var assignment = Assignment.Create(
            channelId,
            userId,
            request.Title,
            request.Description,
            request.DeadlineUtc,
            timeProvider.GetUtcNow().UtcDateTime);

        var attached = await attachments.AttachAsync(FileOwnerType.Assignment, assignment.Id, request.FileIds ?? [], ct);

        if (attached.IsFailure)
            return Result.Failure<AssignmentDto>(attached.Error!);

        db.Assignments.Add(assignment);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(assignment.Id, ct))!);
    }

    public async Task<Result<PagedResult<AssignmentDto>>> ListAsync(Guid channelId, int page, int pageSize, CancellationToken ct)
    {
        var teamId = await access.GetChannelTeamIdAsync(channelId, ct);

        if (teamId is null)
            return Result.Failure<PagedResult<AssignmentDto>>(Errors.ChannelNotFound());

        if (!await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<PagedResult<AssignmentDto>>(Errors.NotTeamMember());

        var rows = await Project(db.Assignments.AsNoTracking()
                .Where(a => a.ChannelId == channelId)
                .OrderByDescending(a => a.CreatedAtUtc)
                .ThenByDescending(a => a.Id))
            .ToPagedResultAsync(page, pageSize, ct);

        return Result.Success(new PagedResult<AssignmentDto>(
            rows.Items.Select(ToDto).ToList(),
            rows.Page,
            rows.PageSize,
            rows.TotalCount));
    }

    public async Task<Result<AssignmentDto>> GetAsync(Guid assignmentId, CancellationToken ct)
    {
        var assignment = await FindAsync(assignmentId, ct);

        if (assignment is null)
            return Result.Failure<AssignmentDto>(Errors.AssignmentNotFound());

        var teamId = await access.GetAssignmentTeamIdAsync(assignmentId, ct);

        if (teamId is null || !await access.IsMemberAsync(teamId.Value, ct))
            return Result.Failure<AssignmentDto>(Errors.NotTeamMember());

        return Result.Success(assignment);
    }

    public async Task<Result<AssignmentDto>> UpdateAsync(Guid assignmentId, UpdateAssignmentRequest request, CancellationToken ct)
    {
        var assignment = await db.Assignments.FirstOrDefaultAsync(a => a.Id == assignmentId, ct);

        if (assignment is null)
            return Result.Failure<AssignmentDto>(Errors.AssignmentNotFound());

        var teamId = await access.GetAssignmentTeamIdAsync(assignmentId, ct);

        if (teamId is null || !await access.IsOwnerAsync(teamId.Value, ct))
            return Result.Failure<AssignmentDto>(Errors.NotTeamOwner());

        if (request.FileIds is { Count: > 0 } fileIds)
        {
            var replaced = await attachments.ReplaceAsync(FileOwnerType.Assignment, assignmentId, fileIds, ct);

            if (replaced.IsFailure)
                return Result.Failure<AssignmentDto>(replaced.Error!);
        }

        assignment.Update(request.Title, request.Description, request.DeadlineUtc, timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success((await FindAsync(assignment.Id, ct))!);
    }

    public async Task<Result> DeleteAsync(Guid assignmentId, CancellationToken ct)
    {
        var assignment = await db.Assignments.FirstOrDefaultAsync(a => a.Id == assignmentId, ct);

        if (assignment is null)
            return Result.Failure(Errors.AssignmentNotFound());

        var teamId = await access.GetAssignmentTeamIdAsync(assignmentId, ct);

        if (teamId is null || !await access.IsOwnerAsync(teamId.Value, ct))
            return Result.Failure(Errors.NotTeamOwner());

        var files = await db.StoredFiles
            .Where(f => f.AssignmentId == assignmentId
                || (f.Comment != null && f.Comment.AssignmentId == assignmentId)
                || (f.Submission != null && f.Submission.AssignmentId == assignmentId))
            .ToListAsync(ct);

        db.Assignments.Remove(assignment);
        await unitOfWork.SaveChangesAsync(ct);
        await attachments.DeletePhysicalAsync(files, ct);

        return Result.Success();
    }

    private async Task<AssignmentDto?> FindAsync(Guid assignmentId, CancellationToken ct)
    {
        var row = await Project(db.Assignments.AsNoTracking().Where(a => a.Id == assignmentId))
            .FirstOrDefaultAsync(ct);

        return row is null ? null : ToDto(row);
    }

    private IQueryable<AssignmentRow> Project(IQueryable<Assignment> assignments)
    {
        var userId = currentUser.UserId;

        return assignments.Select(a => new AssignmentRow(
            a.Id,
            a.ChannelId,
            new UserSummaryDto(a.Author.Id, a.Author.DisplayName, a.Author.Email),
            a.Title,
            a.Description,
            a.DeadlineUtc,
            a.Files
                .OrderBy(f => f.CreatedAtUtc)
                .Select(f => new FileDto(f.Id, f.OriginalName, f.ContentType, f.SizeBytes, f.UploadedByUserId, true, f.CreatedAtUtc))
                .ToList(),
            a.Submissions
                .Where(s => s.StudentId == userId)
                .Select(s => (SubmissionStatus?)s.Status)
                .FirstOrDefault(),
            a.Submissions.Count,
            a.CreatedAtUtc,
            a.UpdatedAtUtc));
    }

    private static AssignmentDto ToDto(AssignmentRow row) =>
        new(
            row.Id,
            row.ChannelId,
            row.Author,
            row.Title,
            row.Description,
            row.DeadlineUtc,
            row.Files,
            row.MyStatus?.ToString() ?? nameof(SubmissionStatus.NotStarted),
            row.SubmissionCount,
            row.CreatedAtUtc,
            row.UpdatedAtUtc);

    private sealed record AssignmentRow(
        Guid Id,
        Guid ChannelId,
        UserSummaryDto Author,
        string Title,
        string Description,
        DateTime? DeadlineUtc,
        IReadOnlyList<FileDto> Files,
        SubmissionStatus? MyStatus,
        int SubmissionCount,
        DateTime CreatedAtUtc,
        DateTime UpdatedAtUtc);
}
