# RuTeams Backend — Step-by-Step Implementation Plan

Read `docs/backend-spec.md` first; it is the source of truth. This plan is self-contained: every step lists the exact files, signatures, routes, edge cases and definition of done. Execute steps strictly in order, one step per session, then `/clear`.

## How to execute a step

1. Read this file and `docs/backend-spec.md`.
2. Create/modify only the files listed in the step (plus files that must be touched to keep the solution compiling).
3. Run `dotnet build backend/RuTeams.slnx` — must end with `0 Error(s)`.
4. Run the step's test command if the step adds tests.
5. Check off the step (`- [ ]` → `- [x]`), run `git status`, stage only intended files, commit with the step's commit message, then report the `Recommended:` tag of the **next** step before the user runs `/clear`.

Conventions for every file: file-scoped namespaces, `Nullable` enabled, modern C# (primary constructors, collection expressions, pattern matching, LINQ), **no `//` or `///` comments**, async methods end with `CancellationToken ct` as the last parameter and forward it to every awaited call that accepts one. Enum values are serialized as strings. JSON is camelCase (ASP.NET Core default for controllers).

## Global environment and versions (verified on this machine)

* .NET SDK `10.0.115`; latest installed (`dotnet --version`).
* `global.json` must contain both the SDK pin and the Microsoft.Testing.Platform opt-in:

```json
{
  "sdk": { "version": "10.0.115", "rollForward": "latestFeature" },
  "test": { "runner": "Microsoft.Testing.Platform" }
}
```

* xUnit v3 projects are **`OutputType=Exe`** and must **not** reference `Microsoft.NET.Test.Sdk` or `xunit.runner.visualstudio` — on .NET 10 that combination fails with `Testing with VSTest target is no longer supported by Microsoft.Testing.Platform`. `dotnet test --solution backend/RuTeams.slnx` works with this setup (`--solution` is mandatory for `.slnx`; passing the path positionally errors with `Specifying a solution for 'dotnet test' should be via '--solution'`).
* Local `dotnet-ef` tool `10.0.15` via `backend/.config/dotnet-tools.json` (`dotnet tool restore`, then `dotnet dotnet-ef …`).
* Solution file is `backend/RuTeams.slnx` (SDK 10 default for `dotnet new sln`).
* Docker 29.9.3 available; image `postgres:17-alpine`.

## Central package versions (`backend/Directory.Packages.props`)

| Package | Version | Used by |
|---|---|---|
| `Microsoft.EntityFrameworkCore` | 10.0.15 | Application, Infrastructure |
| `Microsoft.EntityFrameworkCore.Relational` | 10.0.15 | Infrastructure |
| `Microsoft.EntityFrameworkCore.Design` | 10.0.15 | Infrastructure (PrivateAssets=all) |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.4 | Infrastructure |
| `Microsoft.Extensions.Identity.Core` | 10.0.15 | Infrastructure |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.15 | Application |
| `System.IdentityModel.Tokens.Jwt` | 8.25.0 | Infrastructure |
| `FluentValidation` | 12.2.0 | Application |
| `FluentValidation.DependencyInjectionExtensions` | 12.2.0 | Application |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.15 | Api |
| `Microsoft.AspNetCore.OpenApi` | 10.0.15 | Api |
| `Swashbuckle.AspNetCore` | 10.3.1 | Api (Swagger UI only) |
| `xunit.v3` | 4.0.4 | tests |
| `Shouldly` | 4.3.0 | tests |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.15 | IntegrationTests |
| `Testcontainers.PostgreSql` | 4.17.0 | IntegrationTests |

`ManagePackageVersionsCentrally=true`; project files use `<PackageReference Include="X" />` without `Version`.

## Target file tree

```
backend/
├── RuTeams.slnx
├── global.json
├── Directory.Build.props
├── Directory.Packages.props
├── .editorconfig
├── .gitignore
├── .env.example
├── docker-compose.yml
├── Dockerfile
├── .dockerignore
├── README.md
├── PLAN.md
├── .config/dotnet-tools.json
├── src/
│   ├── RuTeams.Domain/
│   │   ├── RuTeams.Domain.csproj
│   │   ├── Common/Entity.cs
│   │   ├── Enums/UserRole.cs
│   │   ├── Enums/TeamRole.cs
│   │   ├── Enums/SubmissionStatus.cs
│   │   ├── Enums/FileOwnerType.cs
│   │   └── Entities/User.cs
│   │   └── Entities/Team.cs
│   │   └── Entities/TeamMember.cs
│   │   └── Entities/Channel.cs
│   │   └── Entities/Post.cs
│   │   └── Entities/Assignment.cs
│   │   └── Entities/Comment.cs
│   │   └── Entities/StoredFile.cs
│   │   └── Entities/AssignmentSubmission.cs
│   ├── RuTeams.Application/
│   │   ├── RuTeams.Application.csproj
│   │   ├── DependencyInjection.cs
│   │   ├── Common/ErrorType.cs
│   │   ├── Common/Error.cs
│   │   ├── Common/Errors.cs
│   │   ├── Common/Result.cs
│   │   ├── Common/PagedResult.cs
│   │   ├── Common/PaginationExtensions.cs
│   │   ├── Common/IAppDbContext.cs
│   │   ├── Common/IUnitOfWork.cs
│   │   ├── Common/ICurrentUser.cs
│   │   ├── Common/FileRules.cs
│   │   ├── Security/ITeamAccessService.cs
│   │   ├── Security/TeamAccessService.cs
│   │   ├── Abstractions/IJwtTokenGenerator.cs
│   │   ├── Abstractions/IPasswordHasher.cs
│   │   ├── Abstractions/IFileStorage.cs
│   │   ├── Abstractions/IInviteCodeGenerator.cs
│   │   ├── Files/IFileAttachmentService.cs
│   │   ├── Files/FileAttachmentService.cs
│   │   ├── Files/IFileService.cs
│   │   ├── Files/FileService.cs
│   │   ├── Files/FileDownload.cs
│   │   ├── Services/Auth/IAuthService.cs
│   │   ├── Services/Auth/AuthService.cs
│   │   ├── Services/Users/IUserAdminService.cs
│   │   ├── Services/Users/UserAdminService.cs
│   │   ├── Services/Teams/ITeamService.cs
│   │   ├── Services/Teams/TeamService.cs
│   │   ├── Services/Channels/IChannelService.cs
│   │   ├── Services/Channels/ChannelService.cs
│   │   ├── Services/Posts/IPostService.cs
│   │   ├── Services/Posts/PostService.cs
│   │   ├── Services/Assignments/IAssignmentService.cs
│   │   ├── Services/Assignments/AssignmentService.cs
│   │   ├── Services/Submissions/ISubmissionService.cs
│   │   ├── Services/Submissions/SubmissionService.cs
│   │   ├── Services/Comments/ICommentService.cs
│   │   ├── Services/Comments/CommentService.cs
│   │   ├── Contracts/Auth/RegisterRequest.cs
│   │   ├── Contracts/Auth/LoginRequest.cs
│   │   ├── Contracts/Auth/AuthResponse.cs
│   │   ├── Contracts/Users/UserDto.cs
│   │   ├── Contracts/Users/UserSummaryDto.cs
│   │   ├── Contracts/Users/ChangeRoleRequest.cs
│   │   ├── Contracts/Teams/TeamDto.cs
│   │   ├── Contracts/Teams/CreateTeamRequest.cs
│   │   ├── Contracts/Teams/UpdateTeamRequest.cs
│   │   ├── Contracts/Teams/JoinTeamRequest.cs
│   │   ├── Contracts/Teams/InviteCodeResponse.cs
│   │   ├── Contracts/Teams/TransferOwnershipRequest.cs
│   │   ├── Contracts/Teams/TeamMemberDto.cs
│   │   ├── Contracts/Teams/AddMemberRequest.cs
│   │   ├── Contracts/Channels/ChannelDto.cs
│   │   ├── Contracts/Channels/CreateChannelRequest.cs
│   │   ├── Contracts/Channels/UpdateChannelRequest.cs
│   │   ├── Contracts/Posts/PostDto.cs
│   │   ├── Contracts/Posts/CreatePostRequest.cs
│   │   ├── Contracts/Posts/UpdatePostRequest.cs
│   │   ├── Contracts/Assignments/AssignmentDto.cs
│   │   ├── Contracts/Assignments/CreateAssignmentRequest.cs
│   │   ├── Contracts/Assignments/UpdateAssignmentRequest.cs
│   │   ├── Contracts/Submissions/SubmissionDto.cs
│   │   ├── Contracts/Submissions/SubmitAssignmentRequest.cs
│   │   ├── Contracts/Submissions/GradeSubmissionRequest.cs
│   │   ├── Contracts/Submissions/ReturnForRevisionRequest.cs
│   │   ├── Contracts/Comments/CommentDto.cs
│   │   ├── Contracts/Comments/CreateCommentRequest.cs
│   │   ├── Contracts/Comments/UpdateCommentRequest.cs
│   │   ├── Contracts/Files/FileDto.cs
│   │   └── Validators/Auth/RegisterRequestValidator.cs
│   │   └── Validators/Auth/LoginRequestValidator.cs
│   │   └── Validators/Users/ChangeRoleRequestValidator.cs
│   │   └── Validators/Teams/CreateTeamRequestValidator.cs
│   │   └── Validators/Teams/UpdateTeamRequestValidator.cs
│   │   └── Validators/Teams/JoinTeamRequestValidator.cs
│   │   └── Validators/Teams/AddMemberRequestValidator.cs
│   │   └── Validators/Teams/TransferOwnershipRequestValidator.cs
│   │   └── Validators/Channels/CreateChannelRequestValidator.cs
│   │   └── Validators/Channels/UpdateChannelRequestValidator.cs
│   │   └── Validators/Posts/CreatePostRequestValidator.cs
│   │   └── Validators/Posts/UpdatePostRequestValidator.cs
│   │   └── Validators/Assignments/CreateAssignmentRequestValidator.cs
│   │   └── Validators/Assignments/UpdateAssignmentRequestValidator.cs
│   │   └── Validators/Submissions/SubmitAssignmentRequestValidator.cs
│   │   └── Validators/Submissions/GradeSubmissionRequestValidator.cs
│   │   └── Validators/Submissions/ReturnForRevisionRequestValidator.cs
│   │   └── Validators/Comments/CreateCommentRequestValidator.cs
│   │   └── Validators/Comments/UpdateCommentRequestValidator.cs
│   ├── RuTeams.Infrastructure/
│   │   ├── RuTeams.Infrastructure.csproj
│   │   ├── DependencyInjection.cs
│   │   ├── Persistence/AppDbContext.cs
│   │   ├── Persistence/AppDbContextFactory.cs
│   │   ├── Persistence/Configurations/UserConfiguration.cs
│   │   ├── Persistence/Configurations/TeamConfiguration.cs
│   │   ├── Persistence/Configurations/TeamMemberConfiguration.cs
│   │   ├── Persistence/Configurations/ChannelConfiguration.cs
│   │   ├── Persistence/Configurations/PostConfiguration.cs
│   │   ├── Persistence/Configurations/AssignmentConfiguration.cs
│   │   ├── Persistence/Configurations/CommentConfiguration.cs
│   │   ├── Persistence/Configurations/StoredFileConfiguration.cs
│   │   ├── Persistence/Configurations/AssignmentSubmissionConfiguration.cs
│   │   ├── Persistence/Migrations/<generated InitialCreate files>
│   │   ├── Auth/JwtOptions.cs
│   │   ├── Auth/JwtTokenGenerator.cs
│   │   ├── Auth/IdentityPasswordHasher.cs
│   │   ├── Files/FileStorageOptions.cs
│   │   ├── Files/LocalFileStorage.cs
│   │   ├── Files/OrphanFileCleanupService.cs
│   │   └── Common/InviteCodeGenerator.cs
│   └── RuTeams.Api/
│       ├── RuTeams.Api.csproj
│       ├── Program.cs
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── Properties/launchSettings.json
│       ├── Options/SeedOptions.cs
│       ├── Infrastructure/CurrentUser.cs
│       ├── Infrastructure/ErrorResponse.cs
│       ├── Infrastructure/ResultExtensions.cs
│       ├── Infrastructure/GlobalExceptionHandler.cs
│       ├── Infrastructure/ValidationFilter.cs
│       ├── Infrastructure/DatabaseInitializer.cs
│       ├── Infrastructure/AdminSeeder.cs
│       ├── Controllers/AuthController.cs
│       ├── Controllers/AdminUsersController.cs
│       ├── Controllers/TeamsController.cs
│       ├── Controllers/TeamMembersController.cs
│       ├── Controllers/ChannelsController.cs
│       ├── Controllers/PostsController.cs
│       ├── Controllers/AssignmentsController.cs
│       ├── Controllers/SubmissionsController.cs
│       ├── Controllers/CommentsController.cs
│       └── Controllers/FilesController.cs
└── tests/
    ├── RuTeams.UnitTests/
    │   ├── RuTeams.UnitTests.csproj
    │   ├── Common/PaginationExtensionsTests.cs
    │   ├── Domain/AssignmentSubmissionTests.cs
    │   ├── Domain/InviteCodeGeneratorTests.cs
    │   ├── Files/FileRulesTests.cs
    │   └── Validators/RegisterRequestValidatorTests.cs
    └── RuTeams.IntegrationTests/
        ├── RuTeams.IntegrationTests.csproj
        ├── Infrastructure/ApiFactory.cs
        ├── Infrastructure/IntegrationTestBase.cs
        ├── Infrastructure/TestData.cs
        ├── SmokeTests.cs
        ├── Auth/AuthEndpointsTests.cs
        ├── Admin/AdminUsersEndpointsTests.cs
        ├── Teams/TeamsEndpointsTests.cs
        ├── Teams/TeamMembersEndpointsTests.cs
        ├── Channels/ChannelsEndpointsTests.cs
        ├── Posts/PostsEndpointsTests.cs
        ├── Assignments/AssignmentsEndpointsTests.cs
        ├── Assignments/SubmissionLifecycleTests.cs
        ├── Comments/CommentsEndpointsTests.cs
        └── Files/FilesEndpointsTests.cs
```

## Shared contracts to implement exactly as written

### Result / errors

```csharp
public enum ErrorType { Validation, Unauthorized, Forbidden, NotFound, Conflict }

public sealed record Error(string Code, string Message, ErrorType Type, IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static Error Validation(string field, string message);
    public static Error Validation(IReadOnlyDictionary<string, string[]> errors);
    public static Error Unauthorized(string message);
    public static Error Forbidden(string message);
    public static Error NotFound(string message);
    public static Error Conflict(string message);
}

public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }
    public static Result Success();
    public static Result Failure(Error error);
    public static Result<T> Success<T>(T value);
    public static Result<T> Failure<T>(Error error);
}

public sealed class Result<T> : Result
{
    public T Value { get; }
}
```

`Errors` static class (Application/Common/Errors.cs) with factory methods returning `Error`:

| Method | Code | Type | Message |
|---|---|---|---|
| `InvalidCredentials()` | `InvalidCredentials` | Unauthorized | `Invalid email or password.` |
| `EmailAlreadyRegistered()` | `EmailAlreadyRegistered` | Conflict | `A user with this email already exists.` |
| `UserNotFound()` | `UserNotFound` | NotFound | `User not found.` |
| `TeamNotFound()` | `TeamNotFound` | NotFound | `Team not found.` |
| `ChannelNotFound()` | `ChannelNotFound` | NotFound | `Channel not found.` |
| `PostNotFound()` | `PostNotFound` | NotFound | `Post not found.` |
| `AssignmentNotFound()` | `AssignmentNotFound` | NotFound | `Assignment not found.` |
| `CommentNotFound()` | `CommentNotFound` | NotFound | `Comment not found.` |
| `SubmissionNotFound()` | `SubmissionNotFound` | NotFound | `Submission not found.` |
| `FileNotFound()` | `FileNotFound` | NotFound | `File not found.` |
| `NotTeamMember()` | `NotTeamMember` | Forbidden | `You are not a member of this team.` |
| `NotTeamOwner()` | `NotTeamOwner` | Forbidden | `Only the team owner can perform this action.` |
| `Forbidden()` | `Forbidden` | Forbidden | `You do not have permission to perform this action.` |
| `Unauthorized()` | `Unauthorized` | Unauthorized | `Authentication is required.` |
| `AlreadyMember()` | `AlreadyMember` | Conflict | `The user is already a team member.` |
| `OwnerAlreadyAssigned()` | `OwnerAlreadyAssigned` | Conflict | `The team already has an owner.` |
| `CannotRemoveOwner()` | `CannotRemoveOwner` | Conflict | `The team owner cannot be removed without transferring ownership.` |
| `CannotRemoveSelf()` | `CannotRemoveSelf` | Conflict | `You cannot remove yourself from the team.` |
| `CannotChangeOwnRole()` | `CannotChangeOwnRole` | Forbidden | `You cannot change your own role.` |
| `CannotDemoteLastAdmin()` | `CannotDemoteLastAdmin` | Conflict | `The last administrator cannot be demoted.` |
| `CannotGradeOwnSubmission()` | `CannotGradeOwnSubmission` | Forbidden | `You cannot grade your own submission.` |
| `TeamMemberNotFound()` | `TeamMemberNotFound` | NotFound | `Team member not found.` |
| `InvalidStatusTransition()` | `InvalidStatusTransition` | Conflict | `The submission cannot change to this status.` |
| `InviteCodeInvalid()` | `InviteCodeInvalid` | NotFound | `The invite code is invalid.` |
| `ChannelNameTaken()` | `ChannelNameTaken` | Conflict | `A channel with this name already exists in the team.` |
| `FileTooLarge()` | `FileTooLarge` | Validation | `File exceeds the 10 MB limit.` |
| `FileTypeNotAllowed()` | `FileTypeNotAllowed` | Validation | `This file type is not allowed.` |
| `FileNotOwned()` | `FileNotOwned` | Forbidden | `You can only attach files you uploaded.` |
| `FileAlreadyAttached()` | `FileAlreadyAttached` | Conflict | `The file is already attached to another item.` |
| `TooManyAttachments()` | `TooManyAttachments` | Conflict | `At most 10 files can be attached.` |
| `InvalidFileIds()` | `InvalidFileIds` | Validation | `One or more files do not exist.` |

### Paging

```csharp
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public static class PaginationExtensions
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public static (int Page, int PageSize) Normalize(int page, int pageSize);
    public static Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query, int page, int pageSize, CancellationToken ct);
}
```

`Normalize` clamps `page < 1` to `1`, `pageSize < 1` to `DefaultPageSize`, `pageSize > MaxPageSize` to `MaxPageSize`.

### Abstractions

```csharp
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

public interface IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken ct); }

public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAdmin { get; }
    bool IsAuthenticated { get; }
}

public interface IJwtTokenGenerator { (string Token, DateTime ExpiresAtUtc) Generate(User user); }
public interface IPasswordHasher { string Hash(string password); bool Verify(string passwordHash, string password); }
public interface IInviteCodeGenerator { string Generate(); }

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string relativePath, CancellationToken ct);
    Task<Stream?> OpenReadAsync(string relativePath, CancellationToken ct);
    Task DeleteAsync(string relativePath, CancellationToken ct);
}

public sealed record FileDownload(Stream Content, string ContentType, string FileName);

public interface IFileAttachmentService
{
    Task<Result> AttachAsync(FileOwnerType ownerType, Guid ownerId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct);
    Task<Result> ReplaceAsync(FileOwnerType ownerType, Guid ownerId, IReadOnlyCollection<Guid> fileIds, CancellationToken ct);
    Task<IReadOnlyList<FileDto>> ListAsync(FileOwnerType ownerType, Guid ownerId, CancellationToken ct);
    Task DeletePhysicalAsync(IEnumerable<StoredFile> files, CancellationToken ct);
}
```

`FileRules` static class:
```csharp
public static class FileRules
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;
    public const int MaxFilesPerEntity = 10;
    public static readonly string[] BlockedExtensions = [".exe", ".dll", ".so", ".sh", ".bat", ".cmd", ".ps1", ".js", ".msi", ".jar", ".vbs", ".scr", ".com", ".apk", ".dmg", ".iso"];
    public static bool IsAllowed(string originalName);
}
```

`ITeamAccessService`:
```csharp
public interface ITeamAccessService
{
    Task<bool> IsMemberAsync(Guid teamId, CancellationToken ct);
    Task<bool> IsOwnerAsync(Guid teamId, CancellationToken ct);
    Task<Guid?> GetChannelTeamIdAsync(Guid channelId, CancellationToken ct);
    Task<Guid?> GetPostTeamIdAsync(Guid postId, CancellationToken ct);
    Task<Guid?> GetAssignmentTeamIdAsync(Guid assignmentId, CancellationToken ct);
    Task<Guid?> GetCommentTeamIdAsync(Guid commentId, CancellationToken ct);
}
```
Semantics: `IsAdmin` current user → every method returns `true`/actual team id. For non-Admin, `IsMemberAsync` = row exists in `TeamMembers`; `IsOwnerAsync` = row exists with `Role == TeamRole.Owner`. `Get*TeamIdAsync` returns `null` when the entity does not exist.

### DTO shapes

| DTO | Fields |
|---|---|
| `UserDto` | `Guid Id, string Email, string DisplayName, string Role, DateTime CreatedAtUtc` |
| `UserSummaryDto` | `Guid Id, string DisplayName, string Email` |
| `AuthResponse` | `string Token, DateTime ExpiresAtUtc, UserDto User` |
| `TeamDto` | `Guid Id, string Name, string? InviteCode, string? MyRole, int MemberCount, DateTime CreatedAtUtc` |
| `TeamMemberDto` | `Guid UserId, string DisplayName, string Email, string Role, DateTime JoinedAtUtc` |
| `InviteCodeResponse` | `string InviteCode` |
| `ChannelDto` | `Guid Id, Guid TeamId, string Name, DateTime CreatedAtUtc` |
| `FileDto` | `Guid Id, string OriginalName, string ContentType, long SizeBytes, Guid UploadedByUserId, bool IsAttached, DateTime CreatedAtUtc` |
| `PostDto` | `Guid Id, Guid ChannelId, UserSummaryDto Author, string Title, string Content, IReadOnlyList<FileDto> Files, int CommentsCount, DateTime CreatedAtUtc, DateTime UpdatedAtUtc` |
| `CommentDto` | `Guid Id, UserSummaryDto Author, string Content, Guid? PostId, Guid? AssignmentId, IReadOnlyList<FileDto> Files, DateTime CreatedAtUtc, DateTime UpdatedAtUtc` |
| `AssignmentDto` | `Guid Id, Guid ChannelId, UserSummaryDto Author, string Title, string Description, DateTime? DeadlineUtc, IReadOnlyList<FileDto> Files, string MyStatus, int SubmissionCount, DateTime CreatedAtUtc, DateTime UpdatedAtUtc` |
| `SubmissionDto` | `Guid AssignmentId, UserSummaryDto Student, string Status, string? StatusBeforeReview, string Comment, IReadOnlyList<FileDto> Files, DateTime SubmittedAtUtc, int? Grade, string? ReviewComment, DateTime? ReviewedAtUtc, bool IsLate` |

`IsLate` = `DeadlineUtc is not null && !IsLate-flagged` computed as `SubmittedAtUtc > DeadlineUtc`. `MyStatus`/`Status` use enum names (`NotStarted`, `OnReview`, `NeedsRevision`, `Completed`). `TeamDto.InviteCode` and `MyRole` are filled only for the current user's team membership; `InviteCode` is non-null only when the caller is Owner or Admin.

### Request shapes and validation

| Request | Fields | Rules |
|---|---|---|
| `RegisterRequest` | `Email, DisplayName, Password` | Email required, valid, ≤256; DisplayName 1–50; Password 8–128, must contain a letter and a digit (`Matches("^(?=.*[A-Za-z])(?=.*\\d).+$")`) |
| `LoginRequest` | `Email, Password` | both required |
| `ChangeRoleRequest` | `UserRole Role` | must be defined enum value |
| `CreateTeamRequest` / `UpdateTeamRequest` | `Name` | 1–100, trimmed |
| `JoinTeamRequest` | `InviteCode` | required, length 8 |
| `TransferOwnershipRequest` | `Guid NewOwnerUserId` | required non-empty |
| `AddMemberRequest` | `Guid UserId` | required non-empty |
| `CreateChannelRequest` / `UpdateChannelRequest` | `Name` | 1–100 |
| `CreatePostRequest` | `Title, Content, IReadOnlyList<Guid> FileIds` | Title 1–200; Content 1–10000; FileIds ≤10, distinct |
| `UpdatePostRequest` | same as create | same |
| `CreateCommentRequest` | `Content, IReadOnlyList<Guid> FileIds` | Content 1–2000; FileIds rules as above |
| `UpdateCommentRequest` | `Content` | 1–2000 |
| `CreateAssignmentRequest` | `Title, Description, DateTime? DeadlineUtc, IReadOnlyList<Guid> FileIds` | Title 1–200; Description 1–10000; FileIds ≤10 |
| `UpdateAssignmentRequest` | same as create | same |
| `SubmitAssignmentRequest` | `Comment, IReadOnlyList<Guid> FileIds` | Comment 0–2000; FileIds ≤10 |
| `GradeSubmissionRequest` | `int Grade, string? Comment` | Grade 1–5; Comment ≤2000 |
| `ReturnForRevisionRequest` | `string Comment` | 1–2000 |

Validators use `RuleFor(...).NotEmpty().MaximumLength(...)` with explicit English messages and `OverridePropertyName` matching the camelCase JSON field (e.g. `fileIds`).

### Request → response routes (final)

| Method & route | Controller action | Access |
|---|---|---|
| `POST /api/auth/register` | `AuthController.Register` | anonymous |
| `POST /api/auth/login` | `AuthController.Login` | anonymous |
| `GET /api/auth/me` | `AuthController.Me` | authenticated |
| `GET /api/admin/users` | `AdminUsersController.List` | Admin |
| `PUT /api/admin/users/{userId}/role` | `AdminUsersController.ChangeRole` | Admin |
| `POST /api/teams` | `TeamsController.Create` | authenticated |
| `GET /api/teams` | `TeamsController.List` | authenticated |
| `GET /api/teams/{teamId}` | `TeamsController.Get` | member/Admin |
| `PUT /api/teams/{teamId}` | `TeamsController.Update` | Owner/Admin |
| `DELETE /api/teams/{teamId}` | `TeamsController.Delete` | Owner/Admin |
| `POST /api/teams/join` | `TeamsController.Join` | authenticated |
| `POST /api/teams/{teamId}/invite-code/regenerate` | `TeamsController.RegenerateInviteCode` | Owner/Admin |
| `GET /api/teams/{teamId}/members` | `TeamMembersController.List` | member/Admin |
| `POST /api/teams/{teamId}/members` | `TeamMembersController.Add` | Owner/Admin |
| `DELETE /api/teams/{teamId}/members/{userId}` | `TeamMembersController.Remove` | Owner/Admin |
| `POST /api/teams/{teamId}/transfer-ownership` | `TeamMembersController.TransferOwnership` | Owner/Admin |
| `POST /api/teams/{teamId}/channels` | `ChannelsController.Create` | Owner/Admin |
| `GET /api/teams/{teamId}/channels` | `ChannelsController.List` | member/Admin |
| `GET /api/channels/{channelId}` | `ChannelsController.Get` | member/Admin |
| `PUT /api/channels/{channelId}` | `ChannelsController.Update` | Owner/Admin |
| `DELETE /api/channels/{channelId}` | `ChannelsController.Delete` | Owner/Admin |
| `POST /api/channels/{channelId}/posts` | `PostsController.Create` | member/Admin |
| `GET /api/channels/{channelId}/posts` | `PostsController.List` | member/Admin |
| `GET /api/posts/{postId}` | `PostsController.Get` | member/Admin |
| `PUT /api/posts/{postId}` | `PostsController.Update` | author/Owner/Admin |
| `DELETE /api/posts/{postId}` | `PostsController.Delete` | author/Owner/Admin |
| `POST /api/channels/{channelId}/assignments` | `AssignmentsController.Create` | Owner/Admin |
| `GET /api/channels/{channelId}/assignments` | `AssignmentsController.List` | member/Admin |
| `GET /api/assignments/{assignmentId}` | `AssignmentsController.Get` | member/Admin |
| `PUT /api/assignments/{assignmentId}` | `AssignmentsController.Update` | Owner/Admin |
| `DELETE /api/assignments/{assignmentId}` | `AssignmentsController.Delete` | Owner/Admin |
| `GET /api/assignments/{assignmentId}/submissions` | `SubmissionsController.List` | Owner/Admin |
| `GET /api/assignments/{assignmentId}/submissions/me` | `SubmissionsController.GetMine` | member/Admin |
| `POST /api/assignments/{assignmentId}/submissions` | `SubmissionsController.Submit` | member/Admin |
| `DELETE /api/assignments/{assignmentId}/submissions/me` | `SubmissionsController.Withdraw` | member/Admin |
| `POST /api/assignments/{assignmentId}/submissions/{studentId}/grade` | `SubmissionsController.Grade` | Owner/Admin |
| `POST /api/assignments/{assignmentId}/submissions/{studentId}/return` | `SubmissionsController.ReturnForRevision` | Owner/Admin |
| `POST /api/posts/{postId}/comments` | `CommentsController.CreateForPost` | member/Admin |
| `GET /api/posts/{postId}/comments` | `CommentsController.ListForPost` | member/Admin |
| `POST /api/assignments/{assignmentId}/comments` | `CommentsController.CreateForAssignment` | member/Admin |
| `GET /api/assignments/{assignmentId}/comments` | `CommentsController.ListForAssignment` | member/Admin |
| `PUT /api/comments/{commentId}` | `CommentsController.Update` | author/Owner/Admin |
| `DELETE /api/comments/{commentId}` | `CommentsController.Delete` | author/Owner/Admin |
| `POST /api/files` | `FilesController.Upload` | authenticated |
| `GET /api/files/{fileId}` | `FilesController.Download` | team member/Admin/uploader |
| `GET /api/files/{fileId}/metadata` | `FilesController.Metadata` | same as download |
| `GET /api/files/mine` | `FilesController.ListMine` | authenticated |
| `GET /health` | minimal API in `Program.cs` | anonymous |

Controllers translate `Result` to HTTP: `Ok(result.Value)` / `CreatedAtAction(...)` / `NoContent()` / `Problem(result.Error)`; a shared `ControllerBase` extension `IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result, int successStatus = 200)` maps error types: Validation→400, Unauthorized→401, Forbidden→403, NotFound→404, Conflict→409 and always produces `ErrorResponse`. Put that extension in `Api/Infrastructure/ResultExtensions.cs` (add to tree).

---

# Steps

## Step checklist

- [x] Step 1: Scaffold the solution, build configuration and Docker tooling
- [x] Step 2: Domain model
- [ ] Step 3: Application core — Result, paging, abstractions, access service, DI
- [ ] Step 4: Application contracts (DTOs and requests)
- [ ] Step 5: FluentValidation validators
- [ ] Step 6: EF Core persistence and the initial migration
- [ ] Step 7: Infrastructure services and the API host
- [ ] Step 8: Docker Compose, Dockerfile and environment configuration
- [ ] Step 9: Authentication vertical (register, login, me)
- [ ] Step 10: Admin user management and role rules
- [ ] Step 11: Teams core (create, list, get, update, delete, join, invite code)
- [ ] Step 12: Team membership and ownership transfer
- [ ] Step 13: Channels
- [ ] Step 14: Files upload, metadata, download and my-files
- [ ] Step 15: Posts with attachments
- [ ] Step 16: Assignments CRUD
- [ ] Step 17: Comments on posts and assignments
- [ ] Step 18: Submission lifecycle — submit, resubmit, withdraw, my submission
- [ ] Step 19: Review — grading, returning for revision, submissions listing
- [ ] Step 20: Orphan file cleanup, full test sweep and project README

## Step 1: Scaffold the solution, build configuration and Docker tooling

**Recommended: claude-haiku-5-5 + effort medium**

Files: `backend/RuTeams.slnx`, `backend/global.json`, `backend/Directory.Build.props`, `backend/Directory.Packages.props`, `backend/.editorconfig`, `backend/.gitignore`, `backend/src/RuTeams.Domain/RuTeams.Domain.csproj`, `backend/src/RuTeams.Application/RuTeams.Application.csproj`, `backend/src/RuTeams.Infrastructure/RuTeams.Infrastructure.csproj`, `backend/src/RuTeams.Api/RuTeams.Api.csproj`, `backend/tests/RuTeams.UnitTests/RuTeams.UnitTests.csproj`, `backend/tests/RuTeams.IntegrationTests/RuTeams.IntegrationTests.csproj`, `backend/.config/dotnet-tools.json` (generated by `dotnet tool install dotnet-ef --version 10.0.15 --create-manifest-if-needed` inside `backend/`).

Commands:
```
cd backend
dotnet new sln -n RuTeams
dotnet new globaljson --sdk-version 10.0.115        # then add the "test" section
dotnet new classlib -n RuTeams.Domain -o src/RuTeams.Domain -f net10.0
dotnet new classlib -n RuTeams.Application -o src/RuTeams.Application -f net10.0
dotnet new classlib -n RuTeams.Infrastructure -o src/RuTeams.Infrastructure -f net10.0
dotnet new webapi -n RuTeams.Api -o src/RuTeams.Api -f net10.0 --no-openapi
dotnet sln RuTeams.slnx add src/RuTeams.Domain/RuTeams.Domain.csproj src/RuTeams.Application/RuTeams.Application.csproj src/RuTeams.Infrastructure/RuTeams.Infrastructure.csproj src/RuTeams.Api/RuTeams.Api.csproj tests/RuTeams.UnitTests/RuTeams.UnitTests.csproj tests/RuTeams.IntegrationTests/RuTeams.IntegrationTests.csproj
dotnet add src/RuTeams.Application/RuTeams.Application.csproj reference src/RuTeams.Domain/RuTeams.Domain.csproj
dotnet add src/RuTeams.Infrastructure/RuTeams.Infrastructure.csproj reference src/RuTeams.Application/RuTeams.Application.csproj
dotnet add src/RuTeams.Api/RuTeams.Api.csproj reference src/RuTeams.Infrastructure/RuTeams.Infrastructure.csproj src/RuTeams.Application/RuTeams.Application.csproj
dotnet add tests/RuTeams.UnitTests/RuTeams.UnitTests.csproj reference src/RuTeams.Domain/RuTeams.Domain.csproj src/RuTeams.Application/RuTeams.Application.csproj
dotnet add tests/RuTeams.IntegrationTests/RuTeams.IntegrationTests.csproj reference src/RuTeams.Api/RuTeams.Api.csproj src/RuTeams.Infrastructure/RuTeams.Infrastructure.csproj
```

Details:
* Create the two test csproj files by hand (do **not** use `dotnet new xunit`): `Microsoft.NET.Sdk`, `net10.0`, `Nullable`/`ImplicitUsings` enabled, `IsPackable=false`, `OutputType=Exe`, `<Using Include="Xunit" />`; UnitTests references `xunit.v3`, `Shouldly`; IntegrationTests additionally `Microsoft.AspNetCore.Mvc.Testing`, `Testcontainers.PostgreSql`.
* Remove template noise: `Class1.cs` in the three class libraries, `WeatherForecast` sample from `Program.cs`, `RuTeams.Api.http`, and the comment-based default `Program.cs` body (leave a minimal `var builder = WebApplication.CreateBuilder(args); ... app.Run();` and `public partial class Program;`).
* `Directory.Build.props`: `TargetFramework net10.0`, `Nullable enable`, `ImplicitUsings enable`, `LangVersion latest`, `TreatWarningsAsErrors false`. Do not set `TargetFramework` again in csproj files.
* `Directory.Packages.props`: `ManagePackageVersionsCentrally=true` plus every `PackageVersion` from the version table above.
* Api csproj: add `<UserSecretsId>ruteams-api</UserSecretsId>`.
* `.gitignore`: `bin/`, `obj/`, `.uploads/`, `.env`, `*.user`, `.vs/`, `TestResults/`.
* `.editorconfig`: `charset = utf-8`, `indent_style = space`, `indent_size = 4`, `end_of_line = lf`, `insert_final_newline = true`.
* After this step `Microsoft.EntityFrameworkCore.Design` is referenced only by Infrastructure with `PrivateAssets=all`; `Microsoft.Extensions.Identity.Core` by Infrastructure; `System.IdentityModel.Tokens.Jwt` by Infrastructure.

Definition of done: `dotnet build backend/RuTeams.slnx` succeeds with 0 errors; `dotnet test --solution RuTeams.slnx` (from `backend/`) reports `Zero tests ran` — exit code 8 is expected until the first tests land in Step 9.
Commit: `chore(build): scaffold clean architecture solution`

---

## Step 2: Domain model

**Recommended: claude-sonnet-5-5 + effort high**

Files: all of `src/RuTeams.Domain/**` listed in the tree; delete `Class1.cs` if present.

Required API:

```csharp
public abstract class Entity { public Guid Id { get; protected init; } = Guid.CreateVersion7(); }
```
Concrete entities are `sealed` with `private set` properties and static factories; no public parameterless constructors except what EF requires (`private AssignmentSubmission() { }` style is unnecessary — EF sets `private set` properties through reflection; give each entity a `private` parameterless constructor or a public factory + private ctor; use `private` parameterless ctors where a factory exists).

* `User`: `Email`, `NormalizedEmail`, `DisplayName`, `PasswordHash`, `Role` (`UserRole`), `CreatedAtUtc`; `static User Create(string email, string displayName, string passwordHash, UserRole role, DateTime utcNow)` — trims email, sets `NormalizedEmail = email.Trim().ToLowerInvariant()`; `void Rename(string displayName)`; `void SetRole(UserRole role)`; `void SetPasswordHash(string hash)`. `ICollection<TeamMember> Memberships` navigation.
* `Team`: `Name`, `InviteCode`, `CreatedByUserId`, `CreatedAtUtc`; `static Team Create(string name, Guid createdByUserId, string inviteCode, DateTime utcNow)`; `void Rename(string name)`; `void RegenerateInviteCode(string code)`. Nav: `ICollection<TeamMember> Members`, `ICollection<Channel> Channels`.
* `TeamMember`: `TeamId`, `UserId`, `Role`, `JoinedAtUtc`; `static TeamMember Create(Guid teamId, Guid userId, TeamRole role, DateTime utcNow)`; `void ChangeRole(TeamRole role)`. Navs `Team`, `User`.
* `Channel`: `TeamId`, `Name`, `NameNormalized`, `CreatedAtUtc`; `static Channel Create(Guid teamId, string name, DateTime utcNow)` — `NameNormalized = name.Trim().ToLowerInvariant()`, `Name` trimmed; `void Rename(string name)` updates both. Navs `Team`, `ICollection<Post>`, `ICollection<Assignment>`.
* `Post`: `ChannelId`, `AuthorId`, `Title`, `Content`, `CreatedAtUtc`, `UpdatedAtUtc`; `static Post Create(Guid channelId, Guid authorId, string title, string content, DateTime utcNow)`; `void Update(string title, string content, DateTime utcNow)`. Navs `Channel`, `User Author`, `ICollection<Comment>`, `ICollection<StoredFile> Files`.
* `Assignment`: `ChannelId`, `AuthorId`, `Title`, `Description`, `DeadlineUtc`, `CreatedAtUtc`, `UpdatedAtUtc`; `static Assignment Create(...)`; `void Update(string title, string description, DateTime? deadlineUtc, DateTime utcNow)`. Navs `Channel`, `Author`, `ICollection<Comment>`, `ICollection<AssignmentSubmission> Submissions`, `ICollection<StoredFile> Files`.
* `Comment`: `AuthorId`, `Content`, `PostId`, `AssignmentId`, `CreatedAtUtc`, `UpdatedAtUtc`; `static Comment CreateForPost(Guid postId, Guid authorId, string content, DateTime utcNow)`; `static Comment CreateForAssignment(Guid assignmentId, Guid authorId, string content, DateTime utcNow)`; `void Update(string content, DateTime utcNow)`. Navs `Author`, `Post`, `Assignment`, `ICollection<StoredFile> Files`.
* `StoredFile`: `OriginalName`, `StorageName`, `RelativePath`, `ContentType`, `SizeBytes`, `UploadedByUserId`, `PostId`, `AssignmentId`, `CommentId`, `SubmissionId`, `CreatedAtUtc`; `static StoredFile Create(...)`; `bool IsAttached => PostId is not null || AssignmentId is not null || CommentId is not null || SubmissionId is not null`; `void AttachTo(FileOwnerType ownerType, Guid ownerId)` throws `InvalidOperationException` when already attached or when `ownerType` is unknown, sets exactly one FK; `void Detach()` sets all owner FKs to null. Nav `UploadedBy`, `Post`, `Assignment`, `Comment`, `Submission`.
* `AssignmentSubmission`: `AssignmentId`, `StudentId`, `Status`, `StatusBeforeReview`, `Comment`, `SubmittedAtUtc`, `UpdatedAtUtc`, `Grade`, `ReviewComment`, `ReviewedAtUtc`; `static AssignmentSubmission Create(Guid assignmentId, Guid studentId, string comment, DateTime utcNow)` → `Status = OnReview`, `StatusBeforeReview = NotStarted`, `SubmittedAtUtc = UpdatedAtUtc = utcNow`; `bool CanSubmit => Status is NeedsRevision or Completed`; `bool CanWithdraw => Status == OnReview`; `bool CanReview => Status == OnReview`; `bool TrySubmit(string comment, DateTime utcNow)` (guards `CanSubmit`, sets `StatusBeforeReview = Status`, `Status = OnReview`, `Comment = comment`, `UpdatedAtUtc = utcNow`, returns success; does **not** clear grade fields); `bool TryWithdraw(DateTime utcNow)` (guards `CanWithdraw` and `StatusBeforeReview is not null`, `Status = StatusBeforeReview.Value`, `StatusBeforeReview = null`, `UpdatedAtUtc = utcNow`); `bool TryGrade(int grade, string? reviewComment, DateTime utcNow)` (guards `CanReview` and `grade is >= 1 and <= 5`, `Status = Completed`, `Grade = grade`, `ReviewComment = reviewComment ?? ReviewComment`, `ReviewedAtUtc = utcNow`, `StatusBeforeReview = null`); `bool TryReturnForRevision(string reviewComment, DateTime utcNow)` (guards `CanReview` and non-empty comment, `Status = NeedsRevision`, `Grade = null`, `ReviewComment = reviewComment`, `ReviewedAtUtc = utcNow`, `StatusBeforeReview = null`). Navs `Assignment`, `Student`, `ICollection<StoredFile> Files`.

`Enums`: `UserRole { User, Admin }`, `TeamRole { Member, Owner }`, `SubmissionStatus { NotStarted, OnReview, NeedsRevision, Completed }`, `FileOwnerType { Post, Assignment, Comment, Submission }`.

Definition of done: build passes; no reference to EF or any package in Domain; all factories trim/normalize input as described.
Commit: `feat(domain): add entities, enums and state transitions`

---

## Step 3: Application core — Result, paging, abstractions, access service, DI

**Recommended: claude-opus-5-5 + effort high**

Files: `src/RuTeams.Application/RuTeams.Application.csproj` (add package references to `Microsoft.EntityFrameworkCore`, `Microsoft.Extensions.DependencyInjection.Abstractions`, `FluentValidation`, `FluentValidation.DependencyInjectionExtensions`), `Application/DependencyInjection.cs`, `Common/ErrorType.cs`, `Common/Error.cs`, `Common/Errors.cs`, `Common/Result.cs`, `Common/PagedResult.cs`, `Common/PaginationExtensions.cs`, `Common/IAppDbContext.cs`, `Common/IUnitOfWork.cs`, `Common/ICurrentUser.cs`, `Common/FileRules.cs`, `Security/ITeamAccessService.cs`, `Security/TeamAccessService.cs`, `Abstractions/*.cs` (4 files), `Files/FileDownload.cs`.

Details:
* `Result<T>` constructor is internal; factory methods on `Result` create instances. Accessing `Value` on a failed result throws `InvalidOperationException`.
* `TeamAccessService(IAppDbContext db, ICurrentUser currentUser)` implements `ITeamAccessService` with `AsNoTracking()` reads and `CancellationToken` forwarding. Current user `null` `UserId` → `false`/`null`.
* `FileRules.IsAllowed`: lowercases the extension with `Path.GetExtension` and checks `BlockedExtensions`.
* `DependencyInjection.AddApplication(this IServiceCollection services)` registers: `Scoped<ITeamAccessService, TeamAccessService>` and `AddValidatorsFromAssemblyContaining<DependencyInjection>`; services are added in later steps.
* `Application` project must **not** reference `RuTeams.Infrastructure` or `RuTeams.Api`.

Definition of done: build passes; `dotnet build` shows no project-reference cycle.
Commit: `feat(application): add result model, paging and core abstractions`

---

## Step 4: Application contracts (DTOs and requests)

**Recommended: claude-sonnet-5-5 + effort medium**

Files: every `Contracts/**` file from the tree (37 files).

Details: plain `sealed record` types exactly as the DTO/request tables above; no validation attributes; no EF attributes; enum-typed fields (`UserRole`, `SubmissionStatus`, `TeamRole`) where noted, string-typed statuses only in the DTOs (`string Status`, `string MyStatus`) so the API renders enum names without extra configuration. `Guid[]`/`IReadOnlyList<Guid>` for file id lists. Use `IReadOnlyList<T>` in DTOs.

Definition of done: build passes; every request/DTO listed in the tables exists with the exact field names.
Commit: `feat(application): add request and response contracts`

---

## Step 5: FluentValidation validators

**Recommended: claude-sonnet-5-5 + effort medium**

Files: all of `Application/Validators/**` (20 files).

Details:
* One validator per request type, `AbstractValidator<TRequest>` with a primary-constructor-free parameterless class.
* Message format: `"'Email' must not be empty."`, `"'Password' must be between 8 and 128 characters."` etc. Use `OverridePropertyName("fileIds")` so errors are keyed by camelCase field names.
* File-id rule shared as a static `RuleForEach`/custom rule: every id must be non-empty, the collection must be distinct (`FileIds.Distinct().Count() == FileIds.Count`) and ≤ `FileRules.MaxFilesPerEntity`; messages `"fileIds must contain at most 10 items."` and `"fileIds must not contain duplicates."`.
* `ChangeRoleRequestValidator`: `RuleFor(x => x.Role).IsInEnum()`.
* `RegisterRequestValidator` email uses `.EmailAddress()`.
* Do not validate existence/uniqueness in validators — that is service logic.

Definition of done: build passes; `AddValidatorsFromAssemblyContaining<DependencyInjection>` discovers all validators (verify by a temporary `services.BuildServiceProvider().GetServices<IValidator<RegisterRequest>>()` in a unit test added in Step 9, or by build only in this step).
Commit: `feat(application): add FluentValidation validators`

---

## Step 6: EF Core persistence and the initial migration

**Recommended: claude-opus-5-5 + effort high**

Files: `src/RuTeams.Infrastructure/RuTeams.Infrastructure.csproj` (packages: `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Relational`, `Microsoft.EntityFrameworkCore.Design`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.Extensions.Identity.Core`, `System.IdentityModel.Tokens.Jwt`), `Persistence/AppDbContext.cs`, `Persistence/AppDbContextFactory.cs`, `Persistence/Configurations/*.cs` (9 files), `DependencyInjection.cs`, generated `Persistence/Migrations/*`.

Required API:
```csharp
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext, IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Channel> Channels => Set<Channel>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    public Task<int> SaveChangesAsync(CancellationToken ct) => base.SaveChangesAsync(ct);
}

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration);
}
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args);
}
```

Configuration rules per entity (use `IEntityTypeConfiguration<T>` classes):
* `User`: table `Users`; `Id` PK; `Email` max 256 required; `NormalizedEmail` max 256 required unique index `IX_Users_NormalizedEmail`; `DisplayName` max 50; `PasswordHash` max 500; `Role` conversion string max 20; `CreatedAtUtc` `timestamptz`.
* `Team`: `Name` max 100; `InviteCode` max 8 required unique `IX_Teams_InviteCode`; user FK `CreatedByUserId` `Restrict`.
* `TeamMember`: unique `(TeamId, UserId)`; filtered unique index on `TeamId` with `.HasFilter("\"Role\" = 'Owner'")`; `Role` string conversion max 20; FK Team cascade, FK User cascade.
* `Channel`: unique `(TeamId, NameNormalized)`; `Name` max 100; `NameNormalized` max 100; FK Team cascade; index on `TeamId`.
* `Post`: `Title` max 200; `Content` max 10000; FK Channel cascade; FK User `Restrict`; index `(ChannelId, CreatedAtUtc)`.
* `Assignment`: `Title` max 200; `Description` max 10000; FK Channel cascade; FK User `Restrict`; index `(ChannelId, CreatedAtUtc)`.
* `Comment`: `Content` max 2000; FK Post cascade, FK Assignment cascade, FK User `Restrict`; check constraint `CK_Comments_ExactlyOneParent`: `("PostId" IS NOT NULL AND "AssignmentId" IS NULL) OR ("PostId" IS NULL AND "AssignmentId" IS NOT NULL)`.
* `StoredFile`: `OriginalName` max 255; `StorageName` max 100 unique; `RelativePath` max 500; `ContentType` max 150; FK `UploadedByUserId` `Restrict`; FKs `PostId`/`AssignmentId`/`CommentId`/`SubmissionId` cascade; check constraint `CK_StoredFiles_AtMostOneOwner`: `(CASE WHEN "PostId" IS NULL THEN 0 ELSE 1 END + CASE WHEN "AssignmentId" IS NULL THEN 0 ELSE 1 END + CASE WHEN "CommentId" IS NULL THEN 0 ELSE 1 END + CASE WHEN "SubmissionId" IS NULL THEN 0 ELSE 1 END) <= 1`.
* `AssignmentSubmission`: `Status`/`StatusBeforeReview` string conversion max 20; `Comment` max 2000; `ReviewComment` max 2000; unique `(AssignmentId, StudentId)`; FK Assignment cascade; FK User cascade; check `CK_AssignmentSubmissions_Grade`: `"Grade" IS NULL OR ("Grade" >= 1 AND "Grade" <= 5)`; index `(AssignmentId, Status)`.

Other details:
* `AddInfrastructure` registers `AddDbContext<AppDbContext>(o => o.UseNpgsql(configuration.GetConnectionString("Default")))` and `AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>())`, `AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>())`; auth/file services are added in Step 7.
* `AppDbContextFactory` reads `Environment.GetEnvironmentVariable("ConnectionStrings__Default")` with fallback `"Host=localhost;Port=5432;Database=ruteams;Username=ruteams;Password=ruteams"`; builds `NpgsqlDbContextOptionsBuilder` with `MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)`.
* Create the migration: `dotnet tool restore` then
  `dotnet dotnet-ef migrations add InitialCreate --project src/RuTeams.Infrastructure --startup-project src/RuTeams.Api --output-dir Persistence/Migrations`.
* Verify the generated SQL contains the filtered index, both check constraints and unique indexes: `dotnet dotnet-ef migrations script --project src/RuTeams.Infrastructure --startup-project src/RuTeams.Api`.

Definition of done: `dotnet build` passes; migration files exist under `Persistence/Migrations`; `dotnet dotnet-ef migrations list` shows `InitialCreate` as pending. No real secrets in `AppDbContextFactory`.
Commit: `feat(infra): configure EF Core, PostgreSQL mappings and initial migration`

---

## Step 7: Infrastructure services and the API host

**Recommended: claude-opus-5-5 + effort high**

Files: `Infrastructure/Auth/JwtOptions.cs`, `Auth/JwtTokenGenerator.cs`, `Auth/IdentityPasswordHasher.cs`, `Files/FileStorageOptions.cs`, `Files/LocalFileStorage.cs`, `Common/InviteCodeGenerator.cs`; extend `Infrastructure/DependencyInjection.cs`; `src/RuTeams.Api/RuTeams.Api.csproj` (packages `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.AspNetCore.OpenApi`, `Swashbuckle.AspNetCore`); `Api/Program.cs`, `Api/appsettings.json`, `Api/appsettings.Development.json`, `Api/Properties/launchSettings.json`, `Api/Options/SeedOptions.cs`, `Api/Infrastructure/CurrentUser.cs`, `Api/Infrastructure/ErrorResponse.cs`, `Api/Infrastructure/GlobalExceptionHandler.cs`, `Api/Infrastructure/ValidationFilter.cs`, `Api/Infrastructure/ResultExtensions.cs`, `Api/Infrastructure/DatabaseInitializer.cs`, `Api/Infrastructure/AdminSeeder.cs`; tests placeholder `tests/RuTeams.IntegrationTests/Infrastructure/ApiFactory.cs`, `Infrastructure/IntegrationTestBase.cs`, `SmokeTests.cs`.

Details:
* `JwtOptions { string Issuer = "RuTeams"; string Audience = "RuTeams"; string Secret = ""; int AccessTokenLifetimeMinutes = 1440; }`. `JwtTokenGenerator(IOptions<JwtOptions>, TimeProvider)` creates an HS256 token with claims `sub = user.Id`, `email`, `role = user.Role.ToString()`; returns `(token, utcNow.AddMinutes(lifetime))`.
* `IdentityPasswordHasher` registers `IPasswordHasher` implemented with `PasswordHasher<object>` (`Microsoft.AspNetCore.Identity`) using a singleton `PasswordHasher<object>` instance.
* `FileStorageOptions { string RootPath = "uploads"; int OrphanRetentionHours = 24; int CleanupIntervalMinutes = 60; }`. `LocalFileStorage` resolves the root against `IHostEnvironment.ContentRootPath` when relative, `Directory.CreateDirectory` on save, writes with `FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true)`, `OpenReadAsync` returns `null` when the file is missing, `DeleteAsync` swallows `FileNotFoundException`.
* `InviteCodeGenerator` uses `RandomNumberGenerator.GetInt32` over `"ABCDEFGHJKLMNPQRSTUVWXYZ23456789"` and returns 8 characters.
* `AddInfrastructure` additionally registers: `Configure<JwtOptions>(configuration.GetSection("Jwt"))`, `Configure<FileStorageOptions>(configuration.GetSection("FileStorage"))`, `Singleton<IJwtTokenGenerator, JwtTokenGenerator>`, `Singleton<IPasswordHasher, IdentityPasswordHasher>`, `Singleton<IFileStorage, LocalFileStorage>`, `Singleton<IInviteCodeGenerator, InviteCodeGenerator>`, `Singleton(TimeProvider.System)`, and `AddHostedService<OrphanFileCleanupService>` **only in Step 20** (do not reference the class yet).
* `Program.cs` structure:
  * `builder.Services.AddControllers()` (validators are applied per endpoint with `[ValidationFilter<TRequest>]` attributes, not globally); `AddApplication()`; `AddInfrastructure(builder.Configuration)`; `AddHttpContextAccessor()`; `AddScoped<ICurrentUser, CurrentUser>()`; `AddProblemDetails()`; `AddExceptionHandler<GlobalExceptionHandler>()`.
  * Configure `<JwtOptions>` via `builder.Configuration.GetSection("Jwt")`; validate `Secret.Length >= 32` at startup and throw `InvalidOperationException("Jwt:Secret must be at least 32 characters long.")` otherwise.
  * `AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)` with `TokenValidationParameters` (issuer, audience, lifetime, signing key, `RoleClaimType = "role"`, `ClockSkew = TimeSpan.FromSeconds(30)`, `RequireHttpsMetadata = false`); `AddAuthorization()`.
  * OpenAPI: `AddOpenApi(o => o.AddDocumentTransformer(...))` adding `securitySchemes.Bearer` (`http`/`bearer`/`JWT`). The transformer resolves to `500` unless the collections are initialized first (`doc.Components ??= new OpenApiComponents(); doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();` — verified on .NET 10.0.15 with `Microsoft.OpenApi` 2.x). Then `AddSwaggerGen()`.
  * `app.UseExceptionHandler()`; `app.UseAuthentication(); app.UseAuthorization();`.
  * Development only: `app.MapOpenApi(); app.UseSwaggerUI(c => c.SwaggerEndpoint("/openapi/v1.json", "RuTeams API v1"));`.
  * `app.MapGet("/health", async (AppDbContext db, CancellationToken ct) => await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "Healthy" }) : Results.StatusCode(503));`.
  * `app.MapControllers();` `public partial class Program;`.
  * Form/file size limits: `builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = FileRules.MaxFileSizeBytes + 1024 * 1024);` and Kestrel `o.Limits.MaxRequestBodySize = FileRules.MaxFileSizeBytes + 1024 * 1024`.
  * Startup: after `var app = builder.Build();`, run `await DatabaseInitializer.InitializeAsync(app.Services, app.Configuration, app.Logger);` (apply migrations when `Database:ApplyMigrationsOnStartup` is `true`, 10 attempts × 3 s back-off) and `await AdminSeeder.SeedAsync(...)` (creates the Admin only when no Admin exists and `Seed:AdminEmail`/`Seed:AdminPassword` are non-empty; uses `IPasswordHasher`).
* `appsettings.json` keys (no secrets): `ConnectionStrings:Default` = `"Host=localhost;Port=5432;Database=ruteams;Username=ruteams;Password=ruteams"`, `Jwt` (`Issuer`, `Audience`, empty `Secret`, `AccessTokenLifetimeMinutes: 1440`), `FileStorage` (`RootPath: ".uploads"`), `Database:ApplyMigrationsOnStartup: true`, empty `Seed:*`, `Logging` defaults.
* `appsettings.Development.json`: `"DetailedErrors": false`; the developer supplies `Jwt:Secret` via `dotnet user-secrets set "Jwt:Secret" "<64 random chars>" --project src/RuTeams.Api` (documented in README, never committed).
* `ErrorResponse(string Code, string Message, IReadOnlyDictionary<string, string[]>? Errors = null)`.
* `GlobalExceptionHandler : IExceptionHandler` logs via `ILogger`, writes `500` with `{ code = "InternalError", message = "An unexpected error occurred." }` and no exception details.
* `ValidationFilter<TRequest> : IAsyncActionFilter` resolves `IValidator<TRequest>` (if none registered, calls the next delegate), runs `ValidateAsync` with `HttpContext.RequestAborted`, on failure writes `400` `ErrorResponse("Validation", "Validation failed.", groupedErrors)`.
* `ResultExtensions.ToActionResult` maps `Error.Type` to 400/401/403/404/409 with `ObjectResult(ErrorResponse)`.
* `launchSettings.json`: `http` profile with `applicationUrl: "http://localhost:5080"`, `ASPNETCORE_ENVIRONMENT: Development`.
* Integration test infrastructure (created now, used from Step 9): `ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime` owns a `PostgreSqlBuilder("postgres:17-alpine").WithDatabase("ruteams_tests").Build()` container, starts it in `InitializeAsync`, and in `ConfigureWebHost` sets in-memory configuration (`ConnectionStrings:Default`, `Jwt:Secret` = 64-char constant, `Jwt:Issuer/Audience`, `FileStorage:RootPath` = unique temp directory, `Database:ApplyMigrationsOnStartup` = `false`, empty `Seed:*`) and environment `Testing`. After the host is built, `InitializeAsync` creates a scope, calls `db.Database.MigrateAsync()`. `IntegrationTestBase(ApiFactory factory)` resets data with a fixed SQL statement:

```sql
TRUNCATE TABLE "AssignmentSubmissions", "StoredFiles", "Comments", "Assignments", "Posts", "Channels", "TeamMembers", "Teams", "Users" CASCADE;
```
  and exposes `protected HttpClient Client`, `protected ApiFactory Factory`, `protected Task<AuthResponse> RegisterAsync(string? email = null)` using a unique email `user-{Guid.NewGuid():N}@example.com`, password `Password1`, display name `User`. `SmokeTests` asserts `GET /health` returns 200.

Definition of done: `dotnet build` passes; `dotnet test --solution RuTeams.slnx` runs `SmokeTests` green (Docker daemon required); running the API locally serves `/health`, `/openapi/v1.json` (200, contains `securitySchemes.Bearer`) and `/swagger/index.html`.
Commit: `feat(api): add host, JWT auth, error handling, validation filter and OpenAPI`

---

## Step 8: Docker Compose, Dockerfile and environment configuration

**Recommended: claude-haiku-5-5 + effort medium**

Files: `backend/docker-compose.yml`, `backend/Dockerfile`, `backend/.dockerignore`, `backend/.env.example`, `backend/README.md` (replace the Api template README if present; otherwise create at `backend/README.md`).

Details:
* `Dockerfile` (build context `backend/`): stage `build` on `mcr.microsoft.com/dotnet/sdk:10.0` — copy `global.json`, `Directory.Build.props`, `Directory.Packages.props`, all csproj files and `RuTeams.slnx` first, `dotnet restore RuTeams.slnx`, then copy the rest, `dotnet publish src/RuTeams.Api/RuTeams.Api.csproj -c Release -o /app/publish --no-restore`; stage `final` on `mcr.microsoft.com/dotnet/aspnet:10.0`, `WORKDIR /app`, `COPY --from=build /app/publish .`, create user `ruteams` and `chown` `/var/lib/ruteams/uploads`, `USER ruteams`, `ENV ASPNETCORE_URLS=http://+:8080`, `EXPOSE 8080`, `ENTRYPOINT ["dotnet", "RuTeams.Api.dll"]`.
* `docker-compose.yml`:
  * `db`: image `postgres:17-alpine`, `environment` from `${POSTGRES_DB:-ruteams}`, `${POSTGRES_USER:-ruteams}`, `${POSTGRES_PASSWORD:-ruteams}`, volumes `postgres-data:/var/lib/postgresql/data`, ports `5432:5432`, healthcheck `pg_isready -U ${POSTGRES_USER:-ruteams} -d ${POSTGRES_DB:-ruteams}` (interval 5s, retries 10).
  * `api`: `build: { context: ., dockerfile: Dockerfile }`, `depends_on: { db: { condition: service_healthy } }`, environment `ASPNETCORE_ENVIRONMENT=Docker`, `ConnectionStrings__Default=Host=db;Port=5432;Database=${POSTGRES_DB:-ruteams};Username=${POSTGRES_USER:-ruteams};Password=${POSTGRES_PASSWORD:-ruteams}`, `Jwt__Secret=${JWT_SECRET:?JWT_SECRET is required}`, `Jwt__Issuer=RuTeams`, `Jwt__Audience=RuTeams`, `FileStorage__RootPath=/var/lib/ruteams/uploads`, `Database__ApplyMigrationsOnStartup=true`, `Seed__AdminEmail=${SEED_ADMIN_EMAIL:-}`, `Seed__AdminPassword=${SEED_ADMIN_PASSWORD:-}`, `Seed__AdminDisplayName=${SEED_ADMIN_DISPLAY_NAME:-Administrator}`, ports `8080:8080`, volumes `uploads-data:/var/lib/ruteams/uploads`.
  * volumes `postgres-data`, `uploads-data`.
* `.env.example`: `POSTGRES_DB=ruteams`, `POSTGRES_USER=ruteams`, `POSTGRES_PASSWORD=change-me`, `JWT_SECRET=<generate with openssl rand -base64 48>`, `SEED_ADMIN_EMAIL=admin@example.com`, `SEED_ADMIN_PASSWORD=change-me-1`.
* `README.md`: prerequisites, `cp .env.example .env`, dev workflow (`docker compose up -d db` + user-secrets + `dotnet run --project src/RuTeams.Api`), full stack (`docker compose up --build`), migrations commands, test commands, endpoint summary reference to `docs/backend-spec.md`.
* `appsettings.Docker.json` is **not** required; all Docker overrides arrive via environment variables.

Definition of done: `docker compose -f backend/docker-compose.yml config` succeeds with a valid `.env`; `docker build -f backend/Dockerfile -t ruteams-api backend` succeeds; `dotnet build` still passes.
Commit: `chore(docker): add compose stack, API image and environment template`

---

## Step 9: Authentication vertical (register, login, me)

**Recommended: claude-sonnet-5-5 + effort high**

Files: `Application/Services/Auth/IAuthService.cs`, `Services/Auth/AuthService.cs`, `Application/DependencyInjection.cs` (register `IAuthService`), `Api/Controllers/AuthController.cs`; tests `tests/RuTeams.UnitTests/Domain/InviteCodeGeneratorTests.cs`, `Common/PaginationExtensionsTests.cs`, `Files/FileRulesTests.cs`, `Validators/RegisterRequestValidatorTests.cs`, `tests/RuTeams.IntegrationTests/Auth/AuthEndpointsTests.cs`, `Infrastructure/TestData.cs` (shared helpers for later steps).

Service:
```csharp
public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterAsync(RegisterRequest request, CancellationToken ct);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct);
    Task<Result<UserDto>> GetMeAsync(CancellationToken ct);
}
```

Rules:
* Register: trim email, `NormalizedEmail = lowercase`; if `Users.AnyAsync(u => u.NormalizedEmail == normalized, ct)` → `Errors.EmailAlreadyRegistered()` (409); create `User` with `UserRole.User`, hash password, `SaveChangesAsync(ct)`, generate token, return `201` `AuthResponse`.
* Login: find by normalized email; user missing or `IPasswordHasher.Verify` false → `Errors.InvalidCredentials()` (401); return token.
* Me: `ICurrentUser.UserId` null → `Errors.Unauthorized()`; missing user → `Errors.UserNotFound()`; return `UserDto`.
* `UserDto.Role` = `Role.ToString()`.

Controller: `[ApiController] [Route("api/auth")]`, `[AllowAnonymous]` on register/login, `[Authorize]` on `Me`. Use `ValidationFilter<RegisterRequest>` / `<LoginRequest>` attributes. `Register` → `201 CreatedAtAction(nameof(Me), response)`, `Login` → `200`, `Me` → `200`.

Tests:
* Unit: invite code length 8 and alphabet-only, 1000 generated codes distinct enough (assert all match `^[A-HJ-NP-Z2-9]{8}$`); paging normalization clamps; `FileRules` blocks `.exe` case-insensitively and allows `.pdf`; register validator rejects short/no-digit passwords and accepts a valid one.
* Integration (`AuthEndpointsTests`): register returns 201 with token and `role == "User"`; duplicate email (different casing) → 409 `EmailAlreadyRegistered`; weak password → 400 with `errors.password`; login with wrong password → 401; `/api/auth/me` without token → 401; with token → 200 same email; protected-route token works against `/api/auth/me`.

Definition of done: build passes; `dotnet test --solution RuTeams.slnx` green (unit + integration).
Commit: `feat(auth): implement registration, login and current user endpoint`

---

## Step 10: Admin user management and role rules

**Recommended: claude-sonnet-5-5 + effort medium**

Files: `Application/Services/Users/IUserAdminService.cs`, `Services/Users/UserAdminService.cs`, `DependencyInjection.cs`, `Api/Controllers/AdminUsersController.cs`; test `tests/RuTeams.IntegrationTests/Admin/AdminUsersEndpointsTests.cs`.

Service:
```csharp
public interface IUserAdminService
{
    Task<Result<PagedResult<UserDto>>> ListAsync(int page, int pageSize, string? search, CancellationToken ct);
    Task<Result> ChangeRoleAsync(Guid userId, ChangeRoleRequest request, CancellationToken ct);
}
```

Rules:
* Both endpoints `[Authorize(Roles = "Admin")]`.
* List: paged, newest first, optional case-insensitive `search` against `Email`/`DisplayName` (`EF.Functions.ILike(u.Email, $"%{search}%")` or `ToLower().Contains`).
* ChangeRole: target user missing → `UserNotFound`; target is the caller and new role differs → `Errors.CannotChangeOwnRole()` (403); demoting the last Admin (`Role == Admin` and `Users.CountAsync(u => u.Role == Admin) == 1`) → `Errors.CannotDemoteLastAdmin()` (409). Otherwise set role, save, `204`.

Tests: non-admin gets 403; admin lists users; admin promotes a user and that user then reaches an Admin-only route; self-demotion → 403; demoting the only admin → 409; unknown user → 404; search filters results.
Definition of done: build and tests green.
Commit: `feat(admin): add user listing and global role management`

---

## Step 11: Teams core (create, list, get, update, delete, join, invite code)

**Recommended: claude-sonnet-5-5 + effort high**

Files: `Application/Services/Teams/ITeamService.cs`, `Services/Teams/TeamService.cs`, `DependencyInjection.cs`, `Api/Controllers/TeamsController.cs`; test `tests/RuTeams.IntegrationTests/Teams/TeamsEndpointsTests.cs`.

Service:
```csharp
public interface ITeamService
{
    Task<Result<TeamDto>> CreateAsync(CreateTeamRequest request, CancellationToken ct);
    Task<Result<PagedResult<TeamDto>>> ListAsync(int page, int pageSize, CancellationToken ct);
    Task<Result<TeamDto>> GetAsync(Guid teamId, CancellationToken ct);
    Task<Result<TeamDto>> UpdateAsync(Guid teamId, UpdateTeamRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid teamId, CancellationToken ct);
    Task<Result<TeamDto>> JoinByCodeAsync(JoinTeamRequest request, CancellationToken ct);
    Task<Result<InviteCodeResponse>> RegenerateInviteCodeAsync(Guid teamId, CancellationToken ct);
}
```

Rules:
* Create: authenticated user; generate invite code with up to 5 retries while `Teams.AnyAsync(t => t.InviteCode == code, ct)`; insert `Team` + `TeamMember(Role = Owner)`; one `SaveChangesAsync`.
* List: Admin → all teams; others → teams joined via `TeamMembers`; paged, newest first; `MyRole` from the caller's membership; `MemberCount` from `TeamMembers.Count`; `InviteCode` only when Owner/Admin.
* Get: `ITeamAccessService.IsMemberAsync` false → `NotTeamMember`.
* Update/Delete/Regenerate: `IsOwnerAsync` false → `NotTeamOwner` (Admin bypasses; Admin sees invite code).
* Delete: load stored files whose owning post/comment/assignment belongs to the team (`StoredFiles.Include` chain) before deletion; hard-delete team; save; then best-effort delete disk files through `IFileStorage` (inject it into `TeamService` for this purpose only).
* Join: find team by `InviteCode` (uppercase the input); missing → `InviteCodeInvalid`; already a member → `AlreadyMember` (409); add `TeamMember(Member)`, save, return team.
* `TeamDto.MyRole` = role string when the caller is a member, otherwise `null`.

Controller: `[Authorize] [Route("api/teams")]`; `POST ""`, `GET ""`, `GET "{teamId:guid}"`, `PUT "{teamId:guid}"`, `DELETE "{teamId:guid}"`, `POST "join"`, `POST "{teamId:guid}/invite-code/regenerate"`. Use `ValidationFilter<CreateTeamRequest>` etc. Delete → `204`, create → `201 CreatedAtAction(nameof(Get), new { teamId }, dto)`.

Tests: create returns team with 8-char invite code and `myRole == "Owner"`; second user joins by code and sees the team in its list; joining twice → 409; invalid code → 404 `InviteCodeInvalid`; non-member `GET` → 403; member cannot rename/delete → 403; owner renames → 200; regenerate invalidates the old code (old → 404, new → joins); admin lists all teams and can rename a foreign team; delete removes the team and joined member's list no longer contains it; paging returns `totalCount`.
Definition of done: build and tests green.
Commit: `feat(teams): implement team lifecycle, invite codes and joining`

---

## Step 12: Team membership and ownership transfer

**Recommended: claude-opus-5-5 + effort high**

Files: extend `ITeamService`/`TeamService` with membership methods (or add `Application/Services/Teams/ITeamMembershipService.cs` + `TeamMembershipService.cs` — prefer extending the existing service to keep one team aggregate service), `Api/Controllers/TeamMembersController.cs`; test `tests/RuTeams.IntegrationTests/Teams/TeamMembersEndpointsTests.cs`.

Methods:
```csharp
Task<Result<PagedResult<TeamMemberDto>>> ListMembersAsync(Guid teamId, int page, int pageSize, CancellationToken ct);
Task<Result<TeamMemberDto>> AddMemberAsync(Guid teamId, AddMemberRequest request, CancellationToken ct);
Task<Result> RemoveMemberAsync(Guid teamId, Guid userId, CancellationToken ct);
Task<Result> TransferOwnershipAsync(Guid teamId, TransferOwnershipRequest request, CancellationToken ct);
```

Rules:
* List: member/Admin; order Owner first then `JoinedAtUtc`; paged.
* Add: Owner/Admin; target user must exist → `UserNotFound`; already a member → `AlreadyMember`; add `Member` role.
* Remove: Owner/Admin; self-removal → `CannotRemoveSelf` (409, including Admin removing self); target not a member → `TeamMemberNotFound`; non-Admin owner removing the current Owner → `CannotRemoveOwner`; Admin may remove the Owner; removing a member cascades their `AssignmentSubmissions` and `TeamMember` row (DB cascade); posts/comments stay.
* TransferOwnership: Owner/Admin; new owner must be a current member (`NotTeamMember`); atomically demote current Owner to `Member` and promote target to `Owner` in a single `SaveChangesAsync`; no Owner row may be created when one exists (`OwnerAlreadyAssigned` guard).

Controller `[Authorize] [Route("api/teams/{teamId:guid}")]` with actions `GET "members"`, `POST "members"`, `DELETE "members/{userId:guid}"`, `POST "transfer-ownership"`.

Tests: member list shows owner first; non-owner add → 403; add existing → 409; add unknown user → 404; owner removes member → 204 and that user loses channel access (403); owner removes self → 409; admin removes owner → 204; transfer ownership → old owner loses owner rights (403 on rename), new owner gains them; transfer to non-member → 403.
Definition of done: build and tests green.
Commit: `feat(teams): add member management and ownership transfer`

---

## Step 13: Channels

**Recommended: claude-sonnet-5-5 + effort medium**

Files: `Application/Services/Channels/IChannelService.cs`, `Services/Channels/ChannelService.cs`, `DependencyInjection.cs`, `Api/Controllers/ChannelsController.cs`; test `tests/RuTeams.IntegrationTests/Channels/ChannelsEndpointsTests.cs`.

Service:
```csharp
public interface IChannelService
{
    Task<Result<ChannelDto>> CreateAsync(Guid teamId, CreateChannelRequest request, CancellationToken ct);
    Task<Result<PagedResult<ChannelDto>>> ListAsync(Guid teamId, int page, int pageSize, CancellationToken ct);
    Task<Result<ChannelDto>> GetAsync(Guid channelId, CancellationToken ct);
    Task<Result<ChannelDto>> UpdateAsync(Guid channelId, UpdateChannelRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid channelId, CancellationToken ct);
}
```

Rules: create/update/delete need `IsOwnerAsync(teamId)`; list/get need membership. Create checks `Channels.AnyAsync(c => c.TeamId == teamId && c.NameNormalized == normalized, ct)` → `ChannelNameTaken` (409); rename excludes own id from the check. Delete cascades posts/assignments/comments/files; collect their `StoredFile` relative paths before `SaveChangesAsync` and delete disk files best-effort afterwards. Team missing → `TeamNotFound`.

Controller: `[Authorize]`, actions on `api/teams/{teamId:guid}/channels` (create/list) and `api/channels/{channelId:guid}` (get/update/delete); split routes via two `[Route]` attributes on the same controller or one controller with absolute routes — use `[Route("api")]` plus explicit action routes: `[HttpGet("teams/{teamId:guid}/channels")]` etc.

Tests: owner creates channel (201, `nameNormalized` collision with different case → 409); member lists channels; non-member → 403; member create → 403; rename → 200; delete → 204 and subsequent get → 404; admin creates in a foreign team.
Definition of done: build and tests green.
Commit: `feat(channels): implement channel CRUD with team access control`

---

## Step 14: Files upload, metadata, download and my-files

**Recommended: claude-opus-5-5 + effort high**

Files: `Application/Files/IFileService.cs`, `Files/FileService.cs`, `Files/FileAttachmentService.cs`, `Files/IFileAttachmentService.cs`, `DependencyInjection.cs`, `Api/Controllers/FilesController.cs`; tests `tests/RuTeams.IntegrationTests/Files/FilesEndpointsTests.cs`.

Service:
```csharp
public interface IFileService
{
    Task<Result<FileDto>> UploadAsync(Stream content, string originalName, string contentType, long sizeBytes, CancellationToken ct);
    Task<Result<FileDownload>> OpenAsync(Guid fileId, CancellationToken ct);
    Task<Result<FileDto>> GetMetadataAsync(Guid fileId, CancellationToken ct);
    Task<Result<PagedResult<FileDto>>> ListMineAsync(int page, int pageSize, CancellationToken ct);
}
```

Rules:
* Upload: unauthenticated → `Unauthorized`; `sizeBytes > FileRules.MaxFileSizeBytes` → `FileTooLarge` (also rely on the Kestrel/Multipart limits to reject before reading); `FileRules.IsAllowed(originalName)` false → `FileTypeNotAllowed`; `storageName = $"{Guid.NewGuid():N}{Path.GetExtension(originalName).ToLowerInvariant()}"`, relative path `$"{utcNow:yyyy}/{utcNow:MM}/{storageName}"`; `UploadedByUserId = current user`; save via `IFileStorage.SaveAsync` **before** `SaveChangesAsync`; return `FileDto` with `IsAttached = false`.
* Content type: fall back to `application/octet-stream` when the upload reports an empty/content-type-less value.
* Download: load file; if attached, resolve owning team (post → channel → team; assignment → channel → team; comment → parent; submission → assignment → channel → team) and require membership (Admin allowed); if unattached, require uploader or Admin; missing disk file → `FileNotFound`; return stream with original name.
* Metadata: same access rule as download.
* ListMine: current user's uploads, newest first, paged.

Controller: `[Authorize] [Route("api/files")]`; `POST ""` accepts `IFormFile file` (`[FromForm]`), validates presence (`400` `Validation` with `errors.file`), opens `file.OpenReadStream()`; `GET "{fileId:guid}"` returns `File(download.Content, download.ContentType, download.FileName)`; `GET "{fileId:guid}/metadata"`; `GET "mine"`.

Tests: upload returns 201 with metadata and file persisted in the temp root; blocked `.exe` → 400 `FileTypeNotAllowed`; >10 MB → 400/413; upload unauthenticated → 401; download by uploader (unattached) → 200 with original filename; another user downloading an unattached file → 403; unknown file → 404; `mine` paginates; download with `Content-Disposition` containing the original name.
Definition of done: build and tests green.
Commit: `feat(files): implement upload, download, metadata and ownership checks`

---

## Step 15: Posts with attachments

**Recommended: claude-sonnet-5-5 + effort high**

Files: `Application/Services/Posts/IPostService.cs`, `Services/Posts/PostService.cs`, `DependencyInjection.cs`, `Api/Controllers/PostsController.cs`; test `tests/RuTeams.IntegrationTests/Posts/PostsEndpointsTests.cs`.

Service:
```csharp
public interface IPostService
{
    Task<Result<PostDto>> CreateAsync(Guid channelId, CreatePostRequest request, CancellationToken ct);
    Task<Result<PagedResult<PostDto>>> ListAsync(Guid channelId, int page, int pageSize, CancellationToken ct);
    Task<Result<PostDto>> GetAsync(Guid postId, CancellationToken ct);
    Task<Result<PostDto>> UpdateAsync(Guid postId, UpdatePostRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid postId, CancellationToken ct);
}
```

Rules:
* Channel missing → `ChannelNotFound`; membership via `ITeamAccessService.GetChannelTeamIdAsync` + `IsMemberAsync`.
* Create: `IFileAttachmentService.AttachAsync(FileOwnerType.Post, post.Id, request.FileIds, ct)` must run **before** the single `SaveChangesAsync` — it loads the requested `StoredFiles`, validates count/ownership/unattached state, and sets `PostId`; the service assigns the post id itself (`post.Id` is generated by the domain factory, so the attach can precede persistence). On validation failure nothing is persisted and the error is returned. Return the post with files.
* Update: author, team Owner, or Admin; update fields; if `FileIds` non-empty, replace attachments (`ReplaceAsync`), otherwise leave attachments untouched; **never** accept empty-list semantics to mean "remove all" (documented behavior).
* Delete: same permission set; collect attachment paths, delete post, save, delete disk files best-effort.
* `PostDto.CommentsCount` from `Comments.Count(c => c.PostId == postId)`; `Author` from `Users`; `UpdatedAtUtc == CreatedAtUtc` until first update.

Controller: `[Authorize]`; `POST api/channels/{channelId:guid}/posts`, `GET api/channels/{channelId:guid}/posts`, `GET api/posts/{postId:guid}`, `PUT api/posts/{postId:guid}`, `DELETE api/posts/{postId:guid}`.

Tests: member creates post with two uploaded files → files become attached and downloads work; non-member → 403; attach someone else's file → 403 `FileNotOwned`; attach a file twice → 409 `FileAlreadyAttached`; 11 file ids → 400; author edits; other member cannot edit (403) but owner can; delete removes post and `GET` → 404; list is newest-first and paged.
Definition of done: build and tests green.
Commit: `feat(posts): implement post CRUD with attachments`

---

## Step 16: Assignments CRUD

**Recommended: claude-sonnet-5-5 + effort medium**

Files: `Application/Services/Assignments/IAssignmentService.cs`, `Services/Assignments/AssignmentService.cs`, `DependencyInjection.cs`, `Api/Controllers/AssignmentsController.cs`; test `tests/RuTeams.IntegrationTests/Assignments/AssignmentsEndpointsTests.cs`.

Service:
```csharp
public interface IAssignmentService
{
    Task<Result<AssignmentDto>> CreateAsync(Guid channelId, CreateAssignmentRequest request, CancellationToken ct);
    Task<Result<PagedResult<AssignmentDto>>> ListAsync(Guid channelId, int page, int pageSize, CancellationToken ct);
    Task<Result<AssignmentDto>> GetAsync(Guid assignmentId, CancellationToken ct);
    Task<Result<AssignmentDto>> UpdateAsync(Guid assignmentId, UpdateAssignmentRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid assignmentId, CancellationToken ct);
}
```

Rules: create/update/delete require `IsOwnerAsync` of the channel's team (Admin allowed); list/get require membership. Attachments follow Step 15's pattern with `FileOwnerType.Assignment`. `AssignmentDto.MyStatus` = current user's submission status or `"NotStarted"`; `SubmissionCount` = count of submission rows. Delete cascades comments, submissions, files with best-effort disk cleanup.

Controller: `[Authorize]`; `POST/GET api/channels/{channelId:guid}/assignments`, `GET/PUT/DELETE api/assignments/{assignmentId:guid}`.

Tests: owner creates assignment with deadline and file → 201; member creates → 403; `myStatus == "NotStarted"`; deadline past is accepted; member lists; non-member → 403; update with new files replaces attachments; delete removes assignment and attached file metadata (download → 404); admin CRUD on a foreign team.
Definition of done: build and tests green.
Commit: `feat(assignments): implement assignment CRUD`

---

## Step 17: Comments on posts and assignments

**Recommended: claude-sonnet-5-5 + effort medium**

Files: `Application/Services/Comments/ICommentService.cs`, `Services/Comments/CommentService.cs`, `DependencyInjection.cs`, `Api/Controllers/CommentsController.cs`; test `tests/RuTeams.IntegrationTests/Comments/CommentsEndpointsTests.cs`.

Service:
```csharp
public interface ICommentService
{
    Task<Result<CommentDto>> CreateForPostAsync(Guid postId, CreateCommentRequest request, CancellationToken ct);
    Task<Result<CommentDto>> CreateForAssignmentAsync(Guid assignmentId, CreateCommentRequest request, CancellationToken ct);
    Task<Result<PagedResult<CommentDto>>> ListForPostAsync(Guid postId, int page, int pageSize, CancellationToken ct);
    Task<Result<PagedResult<CommentDto>>> ListForAssignmentAsync(Guid assignmentId, int page, int pageSize, CancellationToken ct);
    Task<Result<CommentDto>> UpdateAsync(Guid commentId, UpdateCommentRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid commentId, CancellationToken ct);
}
```

Rules: creation requires team membership of the parent's team; author/Owner/Admin may edit/delete; update does not touch attachments; delete removes attachments metadata and disk files; `CommentDto.PostId`/`AssignmentId` mirror the single parent. Controller routes exactly as the route table: `POST/GET api/posts/{postId:guid}/comments`, `POST/GET api/assignments/{assignmentId:guid}/comments`, `PUT/DELETE api/comments/{commentId:guid}`.

Tests: member comments on post with file → 201 and `postId` set; member comments on assignment → `assignmentId` set; non-member → 403; list newest-first paged; author edits own; another member cannot; owner deletes another member's comment; parent id never both set; deleting the post cascades comments (list → 404).
Definition of done: build and tests green.
Commit: `feat(comments): implement post and assignment comments`

---

## Step 18: Submission lifecycle — submit, resubmit, withdraw, my submission

**Recommended: claude-opus-5-5 + effort xhigh**

Files: `Application/Services/Submissions/ISubmissionService.cs`, `Services/Submissions/SubmissionService.cs`, `DependencyInjection.cs`, `Api/Controllers/SubmissionsController.cs` (submit/withdraw/me/list actions only; grade/return come in Step 19); test `tests/RuTeams.UnitTests/Domain/AssignmentSubmissionTests.cs`, `tests/RuTeams.IntegrationTests/Assignments/SubmissionLifecycleTests.cs`.

Service methods for this step:
```csharp
Task<Result<SubmissionDto>> GetMineAsync(Guid assignmentId, CancellationToken ct);
Task<Result<SubmissionDto>> SubmitAsync(Guid assignmentId, SubmitAssignmentRequest request, CancellationToken ct);
Task<Result<SubmissionDto>> WithdrawAsync(Guid assignmentId, CancellationToken ct);
```

Rules:
* All require the caller to be a team member (`AssignmentNotFound` → 404, non-member → `NotTeamMember` 403).
* `GetMine`: no row → synthesize `SubmissionDto` with `Status = "NotStarted"`, empty comment/files, `SubmittedAtUtc` = `default`, `IsLate = false`.
* `Submit`:
  * No row: create `AssignmentSubmission` (`Status = OnReview`, `StatusBeforeReview = NotStarted`), attach files (`FileOwnerType.Submission`), save, return.
  * Row exists: `Status == OnReview` → `InvalidStatusTransition` (409); `NeedsRevision`/`Completed` → `TrySubmit` (sets `StatusBeforeReview` to the previous status, keeps grade/review fields), replace attachments with the request's files, save.
  * Attach validation before any write; `SubmittedAtUtc` updated each time.
* `Withdraw`:
  * No row → `SubmissionNotFound` (404); `Status != OnReview` → `InvalidStatusTransition` (409).
  * `StatusBeforeReview == NotStarted` (or `null`): remove submission attachments metadata + disk files, remove the row, save, return `SubmissionDto` with `Status = "NotStarted"`.
  * Otherwise `TryWithdraw` (restores `Status = StatusBeforeReview`, clears `StatusBeforeReview`), keep files and grade fields, save, return 200.
* `SubmissionDto.IsLate` = `DeadlineUtc is not null && SubmittedAtUtc > DeadlineUtc`.
* Withdraw route is `DELETE api/assignments/{assignmentId:guid}/submissions/me` returning 200 with the DTO; submit is `POST api/assignments/{assignmentId:guid}/submissions` returning 200 with the DTO; me is `GET .../submissions/me` returning 200.

Unit tests (`AssignmentSubmissionTests`): every transition — submit from `NeedsRevision`/`Completed` sets `StatusBeforeReview` and `OnReview`; submit from `OnReview` rejected; withdraw restores each prior status; withdraw from non-`OnReview` rejected; grade bounds 1–5 accepted, 0/6 rejected; return requires non-empty comment and sets `NeedsRevision` with `Grade = null`.

Integration tests: submit from `NotStarted` → `OnReview` with `isLate` respected (late deadline → true); resubmit from `OnReview` → 409; withdraw first submission → `NotStarted` and files gone; lifecycle `Completed → resubmit (OnReview) → withdraw → Completed` preserves grade; `NeedsRevision → submit → withdraw → NeedsRevision`; non-member submit → 403; unknown assignment → 404; submit with someone else's file → 403.
Definition of done: build, unit and integration tests green.
Commit: `feat(submissions): implement submit, resubmit and withdraw lifecycle`

---

## Step 19: Review — grading, returning for revision, submissions listing

**Recommended: claude-opus-5-5 + effort high**

Files: extend `ISubmissionService`/`SubmissionService`, `Api/Controllers/SubmissionsController.cs`; test additions to `tests/RuTeams.IntegrationTests/Assignments/SubmissionLifecycleTests.cs`.

New methods:
```csharp
Task<Result<PagedResult<SubmissionDto>>> ListAsync(Guid assignmentId, int page, int pageSize, SubmissionStatus? status, CancellationToken ct);
Task<Result<SubmissionDto>> GradeAsync(Guid assignmentId, Guid studentId, GradeSubmissionRequest request, CancellationToken ct);
Task<Result<SubmissionDto>> ReturnForRevisionAsync(Guid assignmentId, Guid studentId, ReturnForRevisionRequest request, CancellationToken ct);
```

Rules:
* All review endpoints require Owner of the assignment's team or Admin (`NotTeamOwner` 403 for members).
* Submission row missing → `SubmissionNotFound`; `Status != OnReview` → `InvalidStatusTransition` (409).
* Grade: `TryGrade(grade, comment, now)`; reviewer is the student and reviewer is not Admin → `Forbidden` with message `You cannot grade your own submission.` (add `Errors.CannotGradeOwnSubmission()` for this message); `Grade` 1–5 validated by FluentValidation; when `Comment` is null the previous `ReviewComment` is kept, when supplied it replaces it.
* ReturnForRevision: `TryReturnForRevision`; comment required by validator.
* List: paged, newest reviewed first by `UpdatedAtUtc`; optional status filter; includes student summary and files.
* Controller: `GET api/assignments/{assignmentId:guid}/submissions?page&pageSize&status`, `POST .../submissions/{studentId:guid}/grade`, `POST .../submissions/{studentId:guid}/return`; both review actions return 200 `SubmissionDto`.

Tests: owner grades → `Completed` with grade; member grading → 403; grade out of range → 400; grade own submission as owner → 403; admin grading own submission → 200; grade from `NotStarted` row → 404; return for revision → `NeedsRevision` and review comment visible to the student; return without comment → 400; list shows all submissions for owner, filtered by status; member calling list → 403; student then resubmits and it appears on `OnReview`.
Definition of done: build and all tests green.
Commit: `feat(submissions): add grading, revision requests and submission listing`

---

## Step 20: Orphan file cleanup, full test sweep and project README

**Recommended: claude-opus-5-5 + effort high**

Files: `Infrastructure/Files/OrphanFileCleanupService.cs`, `Infrastructure/DependencyInjection.cs` (register `AddHostedService<OrphanFileCleanupService>`), `backend/README.md` (final polish), `tests/RuTeams.IntegrationTests/Files/FilesEndpointsTests.cs` (add cleanup test if feasible without long waits), `tests/RuTeams.UnitTests/Validators/RegisterRequestValidatorTests.cs` (final validator coverage), `backend/PLAN.md` (check off every step).

Rules:
* `OrphanFileCleanupService : BackgroundService` with `IServiceScopeFactory`, `IFileStorage`, `IOptions<FileStorageOptions>`, `ILogger`; on every tick (`CleanupIntervalMinutes`, minimum 1) create a scope, compute `cutoff = TimeProvider.GetUtcNow().UtcDateTime.AddHours(-options.OrphanRetentionHours)`, load `StoredFiles` with all owner FKs null and `CreatedAtUtc < cutoff` (take 500), delete disk files through `IFileStorage.DeleteAsync` (catch per-file exceptions and log), remove rows, `SaveChangesAsync`; the whole tick is wrapped in try/catch logging failures so the host never crashes.
* Ensure graceful shutdown honors `stoppingToken`.
* Final sweep: `dotnet build backend/RuTeams.slnx`, `dotnet test --solution RuTeams.slnx`, `docker compose -f backend/docker-compose.yml up -d db`, `dotnet dotnet-ef database update --project src/RuTeams.Infrastructure --startup-project src/RuTeams.Api`, then run the API and manually verify: register → create team → join from a second account → create channel → upload file → create post → create assignment → submit → grade, plus `/openapi/v1.json` and `/swagger/index.html`.
* Verify `git status` contains no `bin/`, `obj/`, `.uploads/`, `.env`, or user secrets.

Definition of done: full build and test suite green; every step in this plan checked; manual smoke flow verified.
Commit: `feat(files): add orphan upload cleanup and finalize project documentation`

---

## Cross-step invariants (check in every step)

* Controllers never reference `AppDbContext`, EF types, or `IQueryable`.
* Application services: at most one `SaveChangesAsync` per public operation, always `await`ed with `ct`.
* Every service method first resolves access (`NotFound` beats `Forbidden` when the entity is missing; `Forbidden` when it exists but the caller lacks rights).
* Admin bypass is implemented only inside `ITeamAccessService` and explicit role checks; do not scatter `IsAdmin` branches.
* All list endpoints normalize paging through `PaginationExtensions.Normalize`.
* Every new public endpoint has at least one integration test asserting its main happy path and one asserting its main denial path.
* No secrets, connection strings with real passwords, or build artifacts are committed.