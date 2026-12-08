# Frontend (`frontend/`)

## Requirements & Planning Sources
- Step-by-step implementation checklist: `frontend/PLAN.md` (`- [ ] Step N: ...`)
- Technical specification: `docs/frontend-spec.md` (scope, layering, routing, screens, copy, visual direction)
- API contract: `docs/backend-spec.md`
- Keep `frontend/PLAN.md` detailed and self-contained (directory tree, components, hooks, types, API client methods, routes, and acceptance criteria) so any step can be executed cleanly after `/clear`.
- Check `docs/frontend-spec.md` before implementing. When design decisions change during specification review (`grilling`), update `docs/frontend-spec.md`, then update `frontend/PLAN.md`, and only then write code.

## Two-Phase Delivery
- **Phase 1 (functional MVP):** full coverage of the existing API, app shell and Teams page close to the reference design, other screens functional and consistent.
- **Phase 2 (visual rebuild):** styling pass over presentational components only, using Figma, pasted snippets, or MCP output. No fixed reference folder is required.
- Phase 2 must never require changes to `src/api`, `src/hooks`, `src/auth`, `src/domain`, or `src/types`. If a visual change needs a data change, it is a spec change, not a styling task.

## Layering (hard rules)
- Dependency direction: `types` ← `api` ← `hooks` ← `pages`; `domain` is pure; `components/**` receive data and callbacks as props.
- `src/components/**` must not import `src/api`, `src/hooks`, or `src/auth`.
- Only `src/app/AppShellContainer.tsx` connects auth state to the presentational `AppShell`.
- All Russian copy lives in `src/domain/labels.ts` and `src/domain/errors.ts`.
- Endpoint modules are thin typed functions; they never format, cache, or hold state.

## API Rules
- Every network call must map to a route in `docs/backend-spec.md`. No mock data, no invented endpoints, no UI that implies a missing feature.
- Non-API elements (global «Задания» feed, «Действия», calendar, gradebook, likes, presence, search, submission history) stay out of the UI except as documented disabled placeholders.
- Downloads use the authenticated blob helper (`filesApi.download` + `saveBlob`), never a bare `<a href>`.
- Attachments use the two-phase flow: `POST /api/files`, then pass `fileIds`.

## Code Style
- Write concise, idiomatic TypeScript and React (functional components, explicit types, early returns, clean helpers, TanStack Query hooks); prefer shorter code when clarity is preserved.
- Do not write comments (`//`, `/* */`, or JSX `{/* */}` comments). Use self-explanatory naming instead.
- No `any`; use `unknown` at boundaries and narrow it.
- Enums are string unions matching the server names exactly.

## Development & Git Commit Protocol
1. Execute `frontend/PLAN.md` strictly one step at a time.
2. After completing each step:
   - Verify the build passes with 0 errors (`npm run build` in `frontend/`).
   - Mark the step completed (`- [x]`) in `frontend/PLAN.md`.
   - Run `git status` and review changes.
   - Stage only intended files for the step and commit using Conventional Commits (for example: `feat(frontend-init): scaffold vite app with tailwind tokens and api proxy`, `feat(auth): add session handling and login pages`).
   - Do not start the next step until the current step and its `frontend/PLAN.md` update are committed.
3. Never commit secrets, `.env` files (except `.env.example`), `dist/`, or `node_modules/`.
