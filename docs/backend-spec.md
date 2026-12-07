# Technical Specification: RuTeams (Back-end API)

## 1. General Information and Technology Stack

* **Project Name:** RuTeams
* **Purpose:** Back-end service for team and channel collaboration with post publishing, assignment distribution and grading, comments, and file attachments.
* **Platform and Stack:** .NET 10, ASP.NET Core Controller API, Clean Architecture.
* **Database and ORM:** PostgreSQL 17, Entity Framework Core 10 (Code First + migrations).
* **Authentication and Authorization:** JWT Bearer (HS256 access token), password hashing.
* **Request Validation:** FluentValidation.
* **File Storage:** Local host/server file system behind an `IFileStorage` abstraction. In Docker the root is a named volume; in local development it is a directory outside `bin/`/`obj/` (`backend/.uploads`).
* **Local infrastructure:** Docker Compose (PostgreSQL + API + volume for uploads).
* **Tests:** xUnit v3 (Microsoft.Testing.Platform), Shouldly, `Microsoft.AspNetCore.Mvc.Testing`, Testcontainers for PostgreSQL.

## 2. Roles and Access Control

### 2.1. Roles

* **Global user roles:** `User`, `Admin`.
* **Team roles:** `Member`, `Owner` (exactly one Owner per team, enforced by a filtered unique index).
* **Assignment statuses (per user per assignment):** `NotStarted`, `OnReview`, `NeedsRevision`, `Completed`.

### 2.2. Rules

* Registration always creates a `User`. There is no self-service elevation to `Admin`.
* The first `Admin` is seeded at startup from configuration (`Seed:AdminEmail`, `Seed:AdminPassword`, `Seed:AdminDisplayName`) only when no `Admin` exists.
* An `Admin` may change any user's global role, but cannot change their own role and cannot demote the last remaining `Admin`.
* Any authenticated user may create a team and becomes its `Owner`.
* A global `Admin` bypasses all team-membership checks and can manage all teams, channels, posts, assignments, comments, files and memberships.

### 2.3. Permission matrix

| Operation | Member | Owner | Admin |
|---|---|---|---|
| Create team | yes | yes | yes |
| View / list team, channels, posts, assignments, comments | yes | yes | yes |
| Rename / delete team | no | yes | yes |
| Regenerate invite code | no | yes | yes |
| List members, add member, remove member | no | yes (not self, not target Owner) | yes |
| Transfer ownership | no | yes | yes |
| Create / rename / delete channel | no | yes | yes |
| Create post / comment | yes | yes | yes |
| Edit / delete own post / comment | yes | yes | yes |
| Edit / delete others' post / comment | no | yes | yes |
| Create / edit / delete assignment | no | yes | yes |
| Submit / resubmit own assignment | yes | yes | yes |
| Withdraw own submission | yes | yes | yes |
| List all submissions, grade, return for revision | no | yes (not own submission) | yes |
| Upload file, download any file of own teams | yes | yes | yes |
| List users, change global role | no | no | yes |

Team membership removal deletes that user's assignment submissions (cascade) but keeps their posts and comments.

## 3. Functional Requirements

### 3.1. Authentication and Users

* `POST /api/auth/register` — `{ email, displayName, password }` → `201` `AuthResponse`.
* `POST /api/auth/login` — `{ email, password }` → `200` `AuthResponse`.
* `GET /api/auth/me` → `200` `UserDto`.
* Email is unique, case-insensitive (stored as `Email` + `NormalizedEmail`).
* Password: 8–128 characters, at least one letter and one digit; hashed with PBKDF2 via ASP.NET Core Identity `PasswordHasher<object>`.
* `AuthResponse` = `{ token, expiresAtUtc, user }`; token lifetime 24 h; claims `sub`, `email`, `role`.
* No refresh tokens, no password reset, no user deletion in v1.

### 3.2. Admin

* `GET /api/admin/users?page&pageSize&search` → `200` `PagedResult<UserDto>`.
* `PUT /api/admin/users/{userId}/role` — `{ role }` → `204`.

### 3.3. Teams and Members

* `POST /api/teams` — `{ name }` → `201` `TeamDto` (creator becomes Owner).
* `GET /api/teams?page&pageSize` → `200` `PagedResult<TeamDto>` (own teams; all teams for Admin).
* `GET /api/teams/{teamId}` → `200` `TeamDto`.
* `PUT /api/teams/{teamId}` — `{ name }` → `200` `TeamDto`.
* `DELETE /api/teams/{teamId}` → `204`.
* `POST /api/teams/join` — `{ inviteCode }` → `200` `TeamDto`; already a member → `409`.
* `POST /api/teams/{teamId}/invite-code/regenerate` → `200` `{ inviteCode }`.
* `POST /api/teams/{teamId}/transfer-ownership` — `{ newOwnerUserId }` → `204`; new owner must be a member.
* Team name: 1–100 chars, unique per user's teams is not required; globally non-empty.
* Invite code: 8 chars from `ABCDEFGHJKLMNPQRSTUVWXYZ23456789`, globally unique, one active code per team, regenerating invalidates the old one; no expiry.
* Members: `GET /api/teams/{teamId}/members?page&pageSize`; `POST /api/teams/{teamId}/members` — `{ userId }` → `201` `TeamMemberDto` (`409` if already member); `DELETE /api/teams/{teamId}/members/{userId}` → `204`.
* Owner cannot remove themselves; only an Admin may remove the current Owner (the team may become owner-less until an Admin transfers ownership).
* No leave-team endpoint in v1.

### 3.4. Channels

* Flat list per team; no private channels.
* `POST /api/teams/{teamId}/channels` — `{ name }` → `201` `ChannelDto`.
* `GET /api/teams/{teamId}/channels?page&pageSize` → `200` `PagedResult<ChannelDto>`.
* `GET /api/channels/{channelId}` → `200` `ChannelDto`.
* `PUT /api/channels/{channelId}` — `{ name }` → `200` `ChannelDto`.
* `DELETE /api/channels/{channelId}` → `204` (cascades posts, assignments, comments, submissions, file metadata; disk files removed best-effort).
* Channel name: 1–100 chars, unique per team case-insensitively (`NameNormalized = lowercase(trim(name))` with a unique index on `(TeamId, NameNormalized)`).

### 3.5. Posts and Comments

* `POST /api/channels/{channelId}/posts` — `{ title, content, fileIds }` → `201` `PostDto`.
* `GET /api/channels/{channelId}/posts?page&pageSize` → `200` `PagedResult<PostDto>` (newest first).
* `GET /api/posts/{postId}` → `200` `PostDto`.
* `PUT /api/posts/{postId}` — `{ title, content, fileIds }` → `200` `PostDto` (author, Owner, Admin).
* `DELETE /api/posts/{postId}` → `204` (author, Owner, Admin).
* Post: `Title` 1–200, `Content` 1–10000, up to 10 attachments.
* `POST /api/posts/{postId}/comments` — `{ content, fileIds }` → `201` `CommentDto`.
* `POST /api/assignments/{assignmentId}/comments` — `{ content, fileIds }` → `201` `CommentDto`.
* `GET /api/posts/{postId}/comments?page&pageSize`, `GET /api/assignments/{assignmentId}/comments?page&pageSize` → `200` `PagedResult<CommentDto>`.
* `PUT /api/comments/{commentId}` — `{ content }` → `200` `CommentDto`; `DELETE /api/comments/{commentId}` → `204` (author, Owner, Admin).
* Comment: `Content` 1–2000, up to 10 attachments. A comment belongs to exactly one parent (post XOR assignment, DB check constraint). No nested threads, no reactions.

### 3.6. Assignments and Submissions

* `POST /api/channels/{channelId}/assignments` — `{ title, description, deadlineUtc?, fileIds }` → `201` `AssignmentDto` (Owner/Admin).
* `GET /api/channels/{channelId}/assignments?page&pageSize`, `GET /api/assignments/{assignmentId}` → `AssignmentDto` (includes `myStatus`, `submissionCount`).
* `PUT /api/assignments/{assignmentId}`, `DELETE /api/assignments/{assignmentId}` (Owner/Admin).
* Assignment: `Title` 1–200, `Description` 1–10000, optional `DeadlineUtc` (informational, submissions after it allowed and flagged `isLate`).
* **State model:** one `AssignmentSubmission` row per `(assignmentId, studentId)` with a unique index. Absence of a row means `NotStarted`. A persisted row never has `Status = NotStarted`.
* **Submit / resubmit:** `POST /api/assignments/{assignmentId}/submissions` — `{ comment, fileIds }`. Allowed from `NotStarted` (creates row), `NeedsRevision`, `Completed`. Sets `StatusBeforeReview` to the previous status, `Status = OnReview`, updates `SubmittedAtUtc`, replaces comment and attachments. `OnReview` → `409`.
* **Withdraw:** `DELETE /api/assignments/{assignmentId}/submissions/me` → `200` `SubmissionDto`. Allowed only when `OnReview`. If `StatusBeforeReview == NotStarted`, the row and its attachments are deleted (`status = NotStarted`). Otherwise `Status = StatusBeforeReview` (grade and review comment from the previous review are preserved).
* **Review:** `POST /api/assignments/{assignmentId}/submissions/{studentId}/grade` — `{ grade (1–5), comment? }` → `Completed`; `POST /api/assignments/{assignmentId}/submissions/{studentId}/return` — `{ comment }` (required, 1–2000) → `NeedsRevision`. Only from `OnReview`; Owner cannot grade their own submission (Admin can); a grade clears the previous review comment only when a new comment is supplied.
* `GET /api/assignments/{assignmentId}/submissions?page&pageSize&status?` (Owner/Admin) and `GET /api/assignments/{assignmentId}/submissions/me` (any member).

### 3.7. Files

* `POST /api/files` (multipart form field `file`) → `201` `FileDto` with `id`. Max 10 MB, blocked extensions (`.exe`, `.dll`, `.so`, `.sh`, `.bat`, `.cmd`, `.ps1`, `.js`, `.msi`, `.jar`, `.vbs`, `.scr`, `.com`, `.apk`, `.dmg`, `.iso`), MIME type taken from the upload, stored as `{root}/{yyyy}/{MM}/{guid}{ext}`, original name and size recorded.
* Only the uploader may attach a file; a file attaches to at most one entity (post, assignment, comment, or submission); max 10 attachments per entity.
* Two-phase flow: upload files first, then pass `fileIds` to create/update requests.
* `GET /api/files/{fileId}` → file stream (`Content-Disposition: attachment`); access: member of the owning entity's team or Admin; unattached files: uploader or Admin only.
* `GET /api/files/{fileId}/metadata` → `FileDto`; `GET /api/files/mine?page&pageSize` → `PagedResult<FileDto>`.
* Unattached files older than 24 h are deleted by a background sweep every hour.
* On entity deletion, database metadata is cascade-deleted and disk files are removed best-effort.

## 4. Data Model

All primary keys are `Guid` (v7, generated in domain factories). All timestamps are UTC `timestamptz`. Enums are persisted as strings (max length 20).

| Entity | Columns / keys | Notes |
|---|---|---|
| `User` | `Id`, `Email` (unique), `NormalizedEmail` (unique), `DisplayName` (50), `PasswordHash`, `Role`, `CreatedAtUtc` | |
| `Team` | `Id`, `Name` (100), `InviteCode` (unique, 8), `CreatedByUserId`, `CreatedAtUtc` | |
| `TeamMember` | `Id`, `TeamId`, `UserId`, `Role`, `JoinedAtUtc` | unique `(TeamId, UserId)`; filtered unique index `TeamId` where `Role = 'Owner'`; cascade from team; cascade from user |
| `Channel` | `Id`, `TeamId`, `Name`, `NameNormalized`, `CreatedAtUtc` | unique `(TeamId, NameNormalized)`; cascade from team |
| `Post` | `Id`, `ChannelId`, `AuthorId`, `Title` (200), `Content` (10000), `CreatedAtUtc`, `UpdatedAtUtc` | cascade from channel |
| `Assignment` | `Id`, `ChannelId`, `AuthorId`, `Title` (200), `Description` (10000), `DeadlineUtc?`, `CreatedAtUtc`, `UpdatedAtUtc` | cascade from channel |
| `Comment` | `Id`, `AuthorId`, `Content` (2000), `PostId?`, `AssignmentId?`, `CreatedAtUtc`, `UpdatedAtUtc` | check: exactly one parent set; cascade from post/assignment |
| `StoredFile` | `Id`, `OriginalName` (255), `StorageName` (100), `RelativePath` (500), `ContentType` (150), `SizeBytes`, `UploadedByUserId`, `PostId?`, `AssignmentId?`, `CommentId?`, `SubmissionId?`, `CreatedAtUtc` | check: at most one owner set; `StorageName` unique; cascade from owning entities; uploader FK `Restrict` |
| `AssignmentSubmission` | `Id`, `AssignmentId`, `StudentId`, `Status`, `StatusBeforeReview?`, `Comment` (2000), `SubmittedAtUtc`, `UpdatedAtUtc`, `Grade?` (1–5), `ReviewComment` (2000), `ReviewedAtUtc?` | unique `(AssignmentId, StudentId)`; cascade from assignment and user; check `Grade between 1 and 5` when not null |

Table names are the pluralized CLR names (`Users`, `Teams`, `TeamMembers`, `Channels`, `Posts`, `Assignments`, `Comments`, `StoredFiles`, `AssignmentSubmissions`).

## 5. API Conventions

* JSON is camelCase. Success responses return the raw DTO (or `204`); no success envelope.
* Error body: `{ "code": "NotFound", "message": "…", "errors": { "field": ["…"] } }`; `errors` is present only for validation failures.
* Status mapping: `Validation → 400`, `Unauthorized → 401`, `Forbidden → 403`, `NotFound → 404`, `Conflict → 409`; unhandled exceptions → `500` with `{ code: "InternalError", message: "An unexpected error occurred." }` and no stack trace.
* Business errors use the `Result`/`Result<T>` pattern; exceptions are reserved for unexpected failures and are handled centrally by `IExceptionHandler`.
* Validation errors use FluentValidation through an MVC action filter and are returned as `400` with field-keyed messages.
* Pagination on every list endpoint: `?page=1&pageSize=20`; `page >= 1`, `pageSize` 1–100 (default 20); response `PagedResult<T>` = `{ items, page, pageSize, totalCount, totalPages }`; deterministic newest-first ordering.
* Controllers only depend on Application service interfaces; they never touch `DbContext`.
* Every async Application service method accepts `CancellationToken` and forwards it to EF/file I/O.
* `GET /health` (anonymous) returns `200` with a database ping.

## 6. Architecture

* `Domain` — entities, enums, invariants, state transitions; no external dependencies.
* `Application` — `Result`, DTOs, FluentValidation validators, service interfaces and implementations, `IAppDbContext`, `IUnitOfWork`, `ICurrentUser`, abstractions (`IJwtTokenGenerator`, `IPasswordHasher`, `IFileStorage`, `IInviteCodeGenerator`). Depends only on `Domain` (plus `Microsoft.EntityFrameworkCore` and FluentValidation packages — no project reference to Infrastructure).
* `Infrastructure` — `AppDbContext`, EF configurations, migrations, JWT generation, password hashing, local file storage, invite-code generation, orphan cleanup background service. Implements Application interfaces.
* `Api` — controllers, JWT authentication setup, exception handler, validation filter, `ICurrentUser` implementation, OpenAPI + Swagger UI, startup migration apply and admin seeding. No direct `DbContext` access outside EF wiring.
* **Unit of Work:** all reads/writes go through `IAppDbContext` (`DbSet<T>` properties); each service performs its mutation and calls `await unitOfWork.SaveChangesAsync(ct)` exactly once per request operation.
* **No MediatR/CQRS:** plain scoped services registered by `AddApplication()`, `AddInfrastructure(configuration)`, `AddApi()`.

## 7. Infrastructure and Deployment

* `backend/docker-compose.yml` services:
  * `db` — `postgres:17-alpine`, `POSTGRES_DB/USER/PASSWORD` from `.env` (defaults `ruteams`), named volume `postgres-data`, host port 5432, `pg_isready` healthcheck.
  * `api` — built from `backend/Dockerfile` (multi-stage, SDK 10 → ASP.NET runtime 10, non-root user), port 8080, waits for `db` health, named volume `uploads-data` mounted at `/var/lib/ruteams/uploads`, connection string `Host=db;Database=…` via environment.
* Development workflow: `docker compose up -d db` + `dotnet run` on the host (uploads to `backend/.uploads`, gitignored); full stack: `docker compose up --build`.
* Configuration: `.env` is gitignored; `.env.example` is committed with placeholder values. Secrets (`Jwt:Secret`, admin seed password, DB password) come from environment/user-secrets.
* Migrations are applied at startup when `Database:ApplyMigrationsOnStartup` (default `true`) with a bounded retry loop (~30 s) so a cold Docker start works.
* OpenAPI: built-in `Microsoft.AspNetCore.OpenApi` document at `/openapi/v1.json` with a bearer security scheme; Swagger UI at `/swagger` in Development only.

## 8. Testing

* `RuTeams.UnitTests` — domain state machine, invite-code format, paging math, representative validators.
* `RuTeams.IntegrationTests` — `WebApplicationFactory` + Testcontainers PostgreSQL 17 (one container per collection, migrations applied once, `TRUNCATE ... CASCADE` between tests). Covers auth, permissions matrix, teams/members, channels, posts/comments, assignment lifecycle, files upload/download/access, admin.
* xUnit v3 with `Microsoft.Testing.Platform` opt-in in `backend/global.json`; no `Microsoft.NET.Test.Sdk` / VSTest references on .NET 10.