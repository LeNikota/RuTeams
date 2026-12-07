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

    public async Task<Result<PagedResult<TeamMemberDto>>> ListMembersAsync(Guid teamId, int page, int pageSize, CancellationToken ct)
    {
        if (!await db.Teams.AnyAsync(t => t.Id == teamId, ct))
            return Result.Failure<PagedResult<TeamMemberDto>>(Errors.TeamNotFound());

        if (!await access.IsMemberAsync(teamId, ct))
            return Result.Failure<PagedResult<TeamMemberDto>>(Errors.NotTeamMember());

        var rows = await db.TeamMembers.AsNoTracking()
            .Where(m => m.TeamId == teamId)
            .OrderBy(m => m.Role == TeamRole.Owner ? 0 : 1)
            .ThenBy(m => m.JoinedAtUtc)
            .Select(m => new MemberRow(m.UserId, m.User.DisplayName, m.User.Email, m.Role, m.JoinedAtUtc))
            .ToPagedResultAsync(page, pageSize, ct);

        return Result.Success(new PagedResult<TeamMemberDto>(
            rows.Items.Select(r => new TeamMemberDto(r.UserId, r.DisplayName, r.Email, r.Role.ToString(), r.JoinedAtUtc.ToUniversalTime())).ToList(),
            rows.Page,
            rows.PageSize,
            rows.TotalCount));
    }

    public async Task<Result<TeamMemberDto>> AddMemberAsync(Guid teamId, AddMemberRequest request, CancellationToken ct)
    {
        if (await ValidateOwnershipAsync(teamId, ct) is { } ownershipError)
            return Result.Failure<TeamMemberDto>(ownershipError);

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.UserId, ct);

        if (user is null)
            return Result.Failure<TeamMemberDto>(Errors.UserNotFound());

        if (await db.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.UserId == request.UserId, ct))
            return Result.Failure<TeamMemberDto>(Errors.AlreadyMember());

        var now = timeProvider.GetUtcNow().UtcDateTime;
        db.TeamMembers.Add(TeamMember.Create(teamId, user.Id, TeamRole.Member, now));
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new TeamMemberDto(user.Id, user.DisplayName, user.Email, nameof(TeamRole.Member), now.ToUniversalTime()));
    }

    public async Task<Result> RemoveMemberAsync(Guid teamId, Guid userId, CancellationToken ct)
    {
        if (await ValidateOwnershipAsync(teamId, ct) is { } ownershipError)
            return Result.Failure(ownershipError);

        if (userId == currentUser.UserId)
            return Result.Failure(Errors.CannotRemoveSelf());

        var member = await db.TeamMembers.FirstOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId, ct);

        if (member is null)
            return Result.Failure(Errors.TeamMemberNotFound());

        if (member.Role == TeamRole.Owner && !currentUser.IsAdmin)
            return Result.Failure(Errors.CannotRemoveOwner());

        db.TeamMembers.Remove(member);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    public async Task<Result> TransferOwnershipAsync(Guid teamId, TransferOwnershipRequest request, CancellationToken ct)
    {
        if (await ValidateOwnershipAsync(teamId, ct) is { } ownershipError)
            return Result.Failure(ownershipError);

        var members = await db.TeamMembers.Where(m => m.TeamId == teamId).ToListAsync(ct);
        var target = members.FirstOrDefault(m => m.UserId == request.NewOwnerUserId);

        if (target is null)
            return Result.Failure(Errors.NotTeamMember());

        var current = members.FirstOrDefault(m => m.Role == TeamRole.Owner);

        if (current is not null && current.UserId != target.UserId)
            current.ChangeRole(TeamRole.Member);

        target.ChangeRole(TeamRole.Owner);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }

    private async Task<Error?> ValidateOwnershipAsync(Guid teamId, CancellationToken ct)
    {
        if (!await db.Teams.AnyAsync(t => t.Id == teamId, ct))
            return Errors.TeamNotFound();

        return await access.IsOwnerAsync(teamId, ct) ? null : Errors.NotTeamOwner();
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

    private sealed record TeamMemberRow(Guid UserId, string DisplayName, string Email, TeamRole Role, DateTime JoinedAtUtc);

    private sealed record MemberRow(Guid UserId, string DisplayName, string Email, TeamRole Role, DateTime JoinedAtUtc);
}
