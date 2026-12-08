# RuTeams API

ASP.NET Core 10 back end for team and channel collaboration: posts, comments, assignments, submission grading and file attachments. PostgreSQL 17 + EF Core 10, JWT bearer auth, FluentValidation, Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`).

The full API contract, permission matrix and data model live in [`../docs/backend-spec.md`](../docs/backend-spec.md).

## Prerequisites

* .NET SDK `10.0.115` (pinned in `global.json`)
* Docker 29+ with the Docker daemon running
* `dotnet-ef` is pinned locally in `.config/dotnet-tools.json` — run `dotnet tool restore` once

## Configuration

Secrets are never committed. Locally they come from user-secrets:

```bash
dotnet user-secrets set "Jwt:Secret" "$(openssl rand -base64 48)" --project src/RuTeams.Api
```

For the Docker stack, copy the template and fill in real values:

```bash
cp .env.example .env
```

`.env` is gitignored; `.env.example` documents every variable (`POSTGRES_*`, `JWT_SECRET`, `SEED_ADMIN_*`).

## Development workflow (database in Docker, API on the host)

```bash
docker compose up -d db

dotnet tool restore
dotnet user-secrets set "Jwt:Secret" "$(openssl rand -base64 48)" --project src/RuTeams.Api
dotnet run --project src/RuTeams.Api
```

The API listens on `http://localhost:5080` (`Properties/launchSettings.json`):

* `GET /health` — database ping
* `/openapi/v1.json` — OpenAPI document with the bearer security scheme
* `/swagger/index.html` — Swagger UI (Development only)

Migrations are applied on startup when `Database:ApplyMigrationsOnStartup` is `true` (the default). Uploads are written to `backend/.uploads/` (gitignored). Optional admin seeding reads `Seed:AdminEmail`, `Seed:AdminPassword` and `Seed:AdminDisplayName`; the Admin is created only when no Admin exists.

## Full stack in Docker

```bash
cp .env.example .env
# set POSTGRES_PASSWORD, a 32+ character JWT_SECRET and, optionally, the admin seed values
docker compose up --build
```

The API is served on `http://localhost:8080`. PostgreSQL data and uploads are kept in the `postgres-data` and `uploads-data` named volumes.

The image restores NuGet packages **offline** from a host-generated `backend/.nuget/` folder, so the build works without reachability to `api.nuget.org` (Docker builds on some networks fail with `NU1301`). Generate or refresh that folder before building for the first time or after changing package versions:

```bash
dotnet restore src/RuTeams.Api/RuTeams.Api.csproj --packages .nuget
docker build -f Dockerfile -t ruteams-api .
```

`.nuget/` is gitignored but intentionally **not** in `.dockerignore`, because the build stage copies it into the image's package cache.

## Migrations

```bash
dotnet tool restore
dotnet dotnet-ef migrations add <Name> --project src/RuTeams.Infrastructure --startup-project src/RuTeams.Api --output-dir Persistence/Migrations
dotnet dotnet-ef database update --project src/RuTeams.Infrastructure --startup-project src/RuTeams.Api
```

## Background maintenance

Unattached uploads older than `FileStorage:OrphanRetentionHours` (default 24) are deleted every `FileStorage:CleanupIntervalMinutes` (default 60, minimum 1) by a hosted `OrphanFileCleanupService`. The sweep removes both the database row and the file on disk; per-file failures are logged and do not stop the host.

## Tests

```bash
dotnet build RuTeams.slnx
dotnet test --solution RuTeams.slnx
```

Integration tests require a running Docker daemon (they start a `postgres:17-alpine` Testcontainer). `--solution` is mandatory for `.slnx` on .NET 10.

## API overview

| Area | Routes |
| --- | --- |
| Health | `GET /health` |
| Auth | `POST /api/auth/register`,<br> `POST /api/auth/login`,<br> `GET /api/auth/me` |
| Admin users | `GET /api/admin/users` (`?page&pageSize&search`),<br> `PUT /api/admin/users/{userId}/role` |
| Teams | `GET/POST /api/teams` (`?page&pageSize`),<br> `GET/PUT/DELETE /api/teams/{teamId}`,<br> `POST /api/teams/join`,<br> `POST /api/teams/{teamId}/invite-code/regenerate` |
| Members | `GET/POST /api/teams/{teamId}/members` (`?page&pageSize`),<br> `DELETE /api/teams/{teamId}/members/{userId}`,<br> `POST /api/teams/{teamId}/transfer-ownership` |
| Channels | `GET/POST /api/teams/{teamId}/channels` (`?page&pageSize`),<br> `GET/PUT/DELETE /api/channels/{channelId}` |
| Posts | `GET/POST /api/channels/{channelId}/posts` (`?page&pageSize`),<br> `GET/PUT/DELETE /api/posts/{postId}` |
| Assignments | `GET/POST /api/channels/{channelId}/assignments` (`?page&pageSize`),<br> `GET/PUT/DELETE /api/assignments/{assignmentId}` |
| Submissions | `GET/POST /api/assignments/{assignmentId}/submissions` (`?page&pageSize&status`),<br> `GET/DELETE /api/assignments/{assignmentId}/submissions/me`,<br> `POST /api/assignments/{assignmentId}/submissions/{studentId}/grade`,<br> `POST /api/assignments/{assignmentId}/submissions/{studentId}/return` |
| Comments | `GET/POST /api/posts/{postId}/comments` (`?page&pageSize`),<br> `GET/POST /api/assignments/{assignmentId}/comments` (`?page&pageSize`),<br> `PUT/DELETE /api/comments/{commentId}` |
| Files | `POST /api/files`,<br> `GET /api/files/{fileId}`,<br> `GET /api/files/{fileId}/metadata`,<br> `GET /api/files/mine` (`?page&pageSize`) |

JSON is camelCase; errors are `{ "code", "message", "errors" }` with status `400/401/403/404/409/500`. List endpoints accept `?page&pageSize` and return `PagedResult<T>`.