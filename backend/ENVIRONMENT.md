# Verified Environment Facts

Facts verified on this machine on 2026-12-07 while preparing `PLAN.md`. Re-verify with the command shown if the toolchain changes.

## Toolchain

| Check | Command | Result |
|---|---|---|
| SDK | `dotnet --version` | `10.0.115` |
| SDK install | `dotnet --list-sdks` | `10.0.115 [/usr/lib/dotnet/sdk]` |
| Docker | `docker --version` | `29.9.3` |
| Docker daemon | `docker info --format '{{.ServerVersion}}'` | `29.9.3` (running) |
| Postgres image | `docker pull postgres:17-alpine` | pulled successfully |
| EF tool | `dotnet tool list -g` | `dotnet-ef 11.0.0` global |

A **local** `dotnet-ef` 10.0.15 is pinned in `backend/.config/dotnet-tools.json` so the tool always matches EF Core 10.

## Package versions (latest stable on nuget.org at the time)

| Package | Version |
|---|---|
| `Microsoft.EntityFrameworkCore` / `.Relational` / `.Design` | 10.0.15 |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.4 |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.15 |
| `Microsoft.AspNetCore.OpenApi` | 10.0.15 |
| `Swashbuckle.AspNetCore` | 10.3.1 |
| `FluentValidation` / `.DependencyInjectionExtensions` | 12.2.0 |
| `Microsoft.Extensions.Identity.Core` | 10.0.15 |
| `System.IdentityModel.Tokens.Jwt` | 8.25.0 |
| `xunit.v3` | 4.0.4 |
| `Shouldly` | 4.3.0 |
| `Microsoft.AspNetCore.Mvc.Testing` | 10.0.15 |
| `Testcontainers.PostgreSql` | 4.17.0 |

`Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0 exists but targets EF Core 11 — use 10.0.4 with EF Core 10.0.15.

## Solution file format

`dotnet new sln -n RuTeams` produces **`RuTeams.slnx`** (XML solution) by default on this SDK. `dotnet new sln -f sln` produces the classic `.sln`.

## xUnit v3 on .NET 10 — VSTest is unsupported

Referencing `xunit.v3` together with `Microsoft.NET.Test.Sdk` (or `xunit.runner.visualstudio`) fails at `dotnet test`:

```
error : Testing with VSTest target is no longer supported by Microsoft.Testing.Platform
        on .NET 10 SDK and later. ... opt-in to the new dotnet test experience.
```

Working configuration (verified: a smoke test ran and passed):

* Test project `OutputType` = `Exe`, `IsPackable` = `false`, `<Using Include="Xunit" />`.
* References: `xunit.v3` (+ `Shouldly`) only — no `Microsoft.NET.Test.Sdk`, no `xunit.runner.visualstudio`.
* `backend/global.json` opts in:

```json
{ "sdk": { "version": "10.0.115", "rollForward": "latestFeature" },
  "test": { "runner": "Microsoft.Testing.Platform" } }
```

* `dotnet test` takes a `.slnx` solution through `--solution`, not positionally (verified):

```
$ dotnet test RuTeams.slnx
Specifying a solution for 'dotnet test' should be via '--solution'.

$ dotnet test --solution RuTeams.slnx
```

* A run with no tests reports `Zero tests ran` and exits with code **8**. That is not a build failure; it stops once real tests exist (Step 9).

## ASP.NET Core 10 OpenAPI + Swagger UI

`AddOpenApi()` + `AddSwaggerGen()` + `MapOpenApi()` + `UseSwaggerUI(c => c.SwaggerEndpoint("/openapi/v1.json", "..."))` coexist and serve one document:

* `/openapi/v1.json` → 200, `"openapi": "3.1.1"`.
* `/swagger/index.html` → 200.

A document transformer that adds a bearer scheme returns **HTTP 500 (`NullReferenceException`)** unless the collections are initialized first:

```csharp
doc.Components ??= new OpenApiComponents();
doc.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
doc.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
{
    Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
};
```

Verified result: `components.securitySchemes.Bearer = { type: http, scheme: bearer, bearerFormat: JWT }`, and a `RequireAuthorization()` endpoint answers 401 without a token.

**Namespace change:** `Microsoft.OpenApi` 2.x moved the model types out of `Microsoft.OpenApi.Models`; the correct namespace is `Microsoft.OpenApi`. `using Microsoft.OpenApi.Models;` fails with CS0234.

## Testcontainers + Npgsql + EF 10

Verified end to end: `new PostgreSqlBuilder("postgres:17-alpine").WithDatabase("ruteams_tests").Build()`, `StartAsync()`, `GetConnectionString()` usable by `UseNpgsql`, and `Database.MigrateAsync()` succeeds once a migration exists. `HasRowVersion()` on a `uint` property mapped without error.

`PostgreSqlBuilder` constructors in 4.17.0: `()`, `(string image)`, `(IImage image)`.

## EF Core tooling

`dotnet tool install dotnet-ef --version 10.0.15 --create-manifest-if-needed` inside `backend/` writes the manifest and restores; `dotnet tool run dotnet-ef --version` → `10.0.15`.

## Local development ports

The `dotnet new webapi` template pins `http://localhost:5047` in `launchSettings.json`. Step 7 replaces it with `http://localhost:5080`.