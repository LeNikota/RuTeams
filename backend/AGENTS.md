# Backend (`backend/`)

## Requirements & Planning Sources
- Step-by-step implementation checklist: `backend/PLAN.md` (`- [ ] Step N: ...`)
- Keep `backend/PLAN.md` detailed and self-contained (file tree, types, interfaces, DTOs, endpoints, and acceptance criteria) so any step can be executed cleanly after `/clear`.

## Code Style
- Write concise, idiomatic modern C# (primary constructors, collection expressions, pattern matching, clear LINQ); prefer shorter expressions when readability stays high.
- Do not write comments (`//` or `///`). Use clear, self-explanatory names instead.

## Development & Git Commit Protocol
1. Execute `backend/PLAN.md` strictly one step at a time.
2. After completing each step:
   - Run `dotnet build backend/RuTeams.slnx` and verify 0 errors.
   - Run relevant tests (`dotnet test --solution backend/RuTeams.slnx`) when applicable to the step.
   - Mark the step completed (`- [x]`) in `backend/PLAN.md`.
   - Run `git status` and review changes.
   - Stage only intended files for the step and commit using Conventional Commits (for example: `feat(domain): add core entities and enums`, `feat(infra): configure EF Core and PostgreSQL migrations`).
   - Do not start the next step until the current step and its `backend/PLAN.md` update are committed.
3. Never commit secrets, connection strings with real passwords, `bin/`, or `obj/`.