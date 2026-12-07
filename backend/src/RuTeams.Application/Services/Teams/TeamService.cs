using Microsoft.EntityFrameworkCore;
using RuTeams.Application.Abstractions;
using RuTeams.Application.Common;
using RuTeams.Application.Contracts.Teams;
using RuTeams.Application.Security;
using RuTeams.Domain.Entities;
using RuTeams.Domain.Enums;

namespace RuTeams.Application.Services.Teams;

public sealed class TeamService(
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ITeamAccessService access,
    IInviteCodeGenerator inviteCodeGenerator,
    IFileStorage fileStorage,
    TimeProvider timeProvider) : ITeamService
{
    private const int InviteCodeAttempts = 5;

    public async Task<Result<TeamDto>> CreateAsync(CreateTeamRequest request, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<TeamDto>(Errors.Unauthorized());

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var team = Team.Create(request.Name, userId, await GenerateUniqueInviteCodeAsync(ct), now);
        db.Teams.Add(team);
        db.TeamMembers.Add(TeamMember.Create(team.Id, userId, TeamRole.Owner, now));
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new TeamDto(team.Id, team.Name, team.InviteCode, nameof(TeamRole.Owner), 1, team.CreatedAtUtc));
    }

    public async Task<Result<PagedResult<TeamDto>>> ListAsync(int page, int pageSize, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var query = db.Teams.AsNoTracking();

        if (!currentUser.IsAdmin)
            query = query.Where(t => t.Members.Any(m => m.UserId == userId));

        var rows = await query
            .OrderByDescending(t => t.CreatedAtUtc)
            .Select(t => new TeamRow(
                t.Id,
                t.Name,
                t.InviteCode,
                t.CreatedAtUtc,
                t.Members.Count,
                t.Members.Where(m => m.UserId == userId).Select(m => (TeamRole?)m.Role).FirstOrDefault()))
            .ToPagedResultAsync(page, pageSize, ct);

        return Result.Success(new PagedResult<TeamDto>(
            rows.Items.Select(ToDto).ToList(),
            rows.Page,
            rows.PageSize,
            rows.TotalCount));
    }

    public async Task<Result<TeamDto>> GetAsync(Guid teamId, CancellationToken ct)
    {
        var row = await FindRowAsync(teamId, ct);

        if (row is null)
            return Result.Failure<TeamDto>(Errors.TeamNotFound());

        if (!await access.IsMemberAsync(teamId, ct))
            return Result.Failure<TeamDto>(Errors.NotTeamMember());

        return Result.Success(ToDto(row));
    }

    public async Task<Result<TeamDto>> UpdateAsync(Guid teamId, UpdateTeamRequest request, CancellationToken ct)
    {
        var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == teamId, ct);

        if (team is null)
            return Result.Failure<TeamDto>(Errors.TeamNotFound());

        if (!await access.IsOwnerAsync(teamId, ct))
            return Result.Failure<TeamDto>(Errors.NotTeamOwner());

        team.Rename(request.Name);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(ToDto((await FindRowAsync(teamId, ct))!));
    }

    public async Task<Result> DeleteAsync(Guid teamId, CancellationToken ct)
    {
        var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == teamId, ct);

        if (team is null)
            return Result.Failure(Errors.TeamNotFound());

        if (!await access.IsOwnerAsync(teamId, ct))
            return Result.Failure(Errors.NotTeamOwner());

        var relativePaths = await GetTeamFilePathsAsync(teamId, ct);

        db.Teams.Remove(team);
        await unitOfWork.SaveChangesAsync(ct);

        foreach (var relativePath in relativePaths)
        {
            try
            {
                await fileStorage.DeleteAsync(relativePath, ct);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        return Result.Success();
    }

    public async Task<Result<TeamDto>> JoinByCodeAsync(JoinTeamRequest request, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
            return Result.Failure<TeamDto>(Errors.Unauthorized());

        var code = request.InviteCode.Trim().ToUpperInvariant();
        var team = await db.Teams.AsNoTracking().FirstOrDefaultAsync(t => t.InviteCode == code, ct);

        if (team is null)
            return Result.Failure<TeamDto>(Errors.InviteCodeInvalid());

        if (await db.TeamMembers.AnyAsync(m => m.TeamId == team.Id && m.UserId == userId, ct))
            return Result.Failure<TeamDto>(Errors.AlreadyMember());

        db.TeamMembers.Add(TeamMember.Create(team.Id, userId, TeamRole.Member, timeProvider.GetUtcNow().UtcDateTime));
        await unitOfWork.SaveChangesAsync(ct);

        var memberCount = await db.TeamMembers.CountAsync(m => m.TeamId == team.Id, ct);

        return Result.Success(new TeamDto(team.Id, team.Name, null, nameof(TeamRole.Member), memberCount, team.CreatedAtUtc));
    }

    public async Task<Result<InviteCodeResponse>> RegenerateInviteCodeAsync(Guid teamId, CancellationToken ct)
    {
        var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == teamId, ct);

        if (team is null)
            return Result.Failure<InviteCodeResponse>(Errors.TeamNotFound());

        if (!await access.IsOwnerAsync(teamId, ct))
            return Result.Failure<InviteCodeResponse>(Errors.NotTeamOwner());

        team.RegenerateInviteCode(await GenerateUniqueInviteCodeAsync(ct));
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new InviteCodeResponse(team.InviteCode));
    }

    private async Task<TeamRow?> FindRowAsync(Guid teamId, CancellationToken ct)
    {
        var userId = currentUser.UserId;

        return await db.Teams.AsNoTracking()
            .Where(t => t.Id == teamId)
            .Select(t => new TeamRow(
                t.Id,
                t.Name,
                t.InviteCode,
                t.CreatedAtUtc,
                t.Members.Count,
                t.Members.Where(m => m.UserId == userId).Select(m => (TeamRole?)m.Role).FirstOrDefault()))
            .FirstOrDefaultAsync(ct);
    }

    private async Task<string> GenerateUniqueInviteCodeAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < InviteCodeAttempts; attempt++)
        {
            var code = inviteCodeGenerator.Generate();

            if (!await db.Teams.AnyAsync(t => t.InviteCode == code, ct))
                return code;
        }

        throw new InvalidOperationException(Errors.InviteCodeGenerationFailed().Message);
    }

    private Task<List<string>> GetTeamFilePathsAsync(Guid teamId, CancellationToken ct) =>
        db.StoredFiles.AsNoTracking()
            .Where(f =>
                (f.Post != null && f.Post.Channel.TeamId == teamId)
                || (f.Assignment != null && f.Assignment.Channel.TeamId == teamId)
                || (f.Submission != null && f.Submission.Assignment.Channel.TeamId == teamId)
                || (f.Comment != null && (
                    (f.Comment.Post != null && f.Comment.Post.Channel.TeamId == teamId)
                    || (f.Comment.Assignment != null && f.Comment.Assignment.Channel.TeamId == teamId))))
            .Select(f => f.RelativePath)
            .ToListAsync(ct);

    private TeamDto ToDto(TeamRow row) =>
        new(row.Id, row.Name, currentUser.IsAdmin || row.MyRole == TeamRole.Owner ? row.InviteCode : null, row.MyRole?.ToString(), row.MemberCount, row.CreatedAtUtc);

    private sealed record TeamRow(Guid Id, string Name, string InviteCode, DateTime CreatedAtUtc, int MemberCount, TeamRole? MyRole);
}
