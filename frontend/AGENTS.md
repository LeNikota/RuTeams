# Frontend (`frontend/`)

## Requirements & Planning Sources
- Step-by-step implementation checklist: `frontend/PLAN.md` (`- [ ] Step N: ...`)
- Keep `frontend/PLAN.md` detailed and self-contained (directory tree, components, hooks, types, API client methods, routes, and acceptance criteria) so any step can be executed cleanly after `/clear`.
- Check `docs/frontend-spec.md` before implementing. When design decisions change during specification review (`grilling`), update `docs/frontend-spec.md`, then update `frontend/PLAN.md`, and only then write code.

## Code Style
- Write concise, idiomatic TypeScript and React (functional components, explicit types, early returns, clean helpers, TanStack Query hooks); prefer shorter code when clarity is preserved.
- Do not write comments (`//`, `/* */`, or JSX `{/* */}` comments). Use self-explanatory naming instead.

## Development & Git Commit Protocol
1. Execute `frontend/PLAN.md` strictly one step at a time.
2. After completing each step:
  - Verify the build passes with 0 errors (`npm run build` in `frontend/`).
  - Mark the step completed (`- [x]`) in `frontend/PLAN.md`.
  - Run `git status` and review changes.
  - Stage only intended files for the step and commit using Conventional Commits (for example: `feat(frontend-init): scaffold vite app and api client`, `feat(auth-ui): add login and registration views`).
  - Do not start the next step until the current step and its `frontend/PLAN.md` update are committed.
3. Never commit secrets, `.env` files, `dist/`, or `node_modules/`.