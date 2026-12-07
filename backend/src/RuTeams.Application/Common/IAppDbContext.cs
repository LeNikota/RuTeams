using Microsoft.EntityFrameworkCore;
using RuTeams.Domain.Entities;

namespace RuTeams.Application.Common;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Team> Teams { get; }
    DbSet<TeamMember> TeamMembers { get; }
    DbSet<Channel> Channels { get; }
    DbSet<Post> Posts { get; }
    DbSet<Assignment> Assignments { get; }
    DbSet<Comment> Comments { get; }
    DbSet<StoredFile> StoredFiles { get; }
    DbSet<AssignmentSubmission> AssignmentSubmissions { get; }
}