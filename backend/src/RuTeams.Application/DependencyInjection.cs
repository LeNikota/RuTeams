using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RuTeams.Application.Files;
using RuTeams.Application.Security;
using RuTeams.Application.Services.Assignments;
using RuTeams.Application.Services.Auth;
using RuTeams.Application.Services.Channels;
using RuTeams.Application.Services.Comments;
using RuTeams.Application.Services.Posts;
using RuTeams.Application.Services.Submissions;
using RuTeams.Application.Services.Teams;
using RuTeams.Application.Services.Users;

namespace RuTeams.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITeamAccessService, TeamAccessService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IChannelService, ChannelService>();
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<IAssignmentService, AssignmentService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<ISubmissionService, SubmissionService>();
        services.AddScoped<IFileService, FileService>();
        services.AddScoped<IFileAttachmentService, FileAttachmentService>();
        services.AddValidatorsFromAssemblyContaining<TeamAccessService>();
        return services;
    }
}