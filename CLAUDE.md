## Requirements & Planning Sources
- The up-to-date backend technical specification is located at `docs/backend-spec.md`.
- The step-by-step backend implementation plan is saved in `backend/PLAN.md` as a checklist of stages (`- [ ] Step N: ...`).
- `backend/PLAN.md` must be maximally detailed and self-contained (including the target directory and file tree, exact names of classes, interfaces, DTOs, endpoints, acceptance criteria, and a `Recommended: <model> + <effort>` tag for each step) so that any step can be executed reliably after `/clear` without architectural guesswork.
- Always check the specification before implementing. If new decisions are made during `grilling`, update `docs/backend-spec.md` first, then create or update `backend/PLAN.md`, and only then proceed to writing code.

## Code Style
- Keep code concise and idiomatic (use modern C# features like primary constructors, collection expressions, pattern matching, and LINQ where clear); if something can be written shorter without hurting readability, write it shorter.
- Do not write comments (`//` or `///`). Rely on self-explanatory naming instead.

## Development & Git Commit Protocol
1. Follow the approved step-by-step plan in `backend/PLAN.md` strictly (one step at a time).
2. After completing **each** logical step of the plan:
   - Verify that the solution builds without errors (`dotnet build`).
   - Check off the completed step in `backend/PLAN.md` (`- [x]`).
   - Run `git status` to review changes.
   - Stage and commit with a clear Conventional Commits message (e.g., `feat(domain): add core entities and enums`, `feat(infra): configure EF Core and PostgreSQL migrations`).
   - Do not move on to the next step until the current step and the `backend/PLAN.md` update are committed.
   - State the recommended model (`claude-haiku-5-5`, `claude-sonnet-5-5`, or `claude-opus-5-5`) and `/effort` level (`low`, `medium`, `high`, `xhigh`) for the next step in `backend/PLAN.md` before I run `/clear`.
3. Never commit secrets, connection strings with real passwords, or temporary build artifacts (`bin/`, `obj/`).