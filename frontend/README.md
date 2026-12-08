# RuTeams Front-end

React single-page web client for team and channel collaboration: teams and members, channels, posts, assignments, submissions and grading, comments and file attachments. It covers the full API surface described in [`../docs/backend-spec.md`](../docs/backend-spec.md); the scope, routing, layering and copy rules live in [`../docs/frontend-spec.md`](../docs/frontend-spec.md).

## Stack

* React 19 + TypeScript 5.9 (`strict`, `noUnusedLocals`, `noUnusedParameters`, `verbatimModuleSyntax`)
* Vite 7 with `@vitejs/plugin-react`
* Tailwind CSS 4 via `@tailwindcss/vite` (CSS-first `@theme` tokens, no config file)
* React Router 7 (`createBrowserRouter`, nested routes)
* TanStack Query 5 (query-key factory, explicit invalidation, `useInfiniteQuery` for comments)
* Axios (single instance, bearer interceptor, normalized `ApiError`)
* Lucide React

## Prerequisites

* Node `20+` and npm `10+`
* The API running on `http://localhost:5080` — see [`../backend/README.md`](../backend/README.md)

## Install and run

```bash
npm install
npm run dev
```

The dev server listens on `http://localhost:5173`.

```bash
npm run build    # tsc -b && vite build
npm run preview  # serve the production build
```

## Environment

`.env.example` documents a single variable:

```bash
VITE_API_BASE_URL=
```

It stays empty in development because the Vite dev proxy forwards `/api` and `/health` to `http://localhost:5080` (`vite.config.ts`). The API has no CORS policy, so the proxy is mandatory locally. In production the SPA is served from the same origin as the API (or behind a reverse proxy), so the base URL can stay empty as well; set it only when the API lives on another origin.

## Project layout

Dependency direction is one-way: `types` ← `api` ← `hooks` ← `pages`. `domain` is pure and `components/**` are presentational — they receive data and callbacks as props and never import `api`, `hooks` or `auth`. Only `src/app/AppShellContainer.tsx` connects auth state to the shell.

```
src/
├── api/          # axios instance, error normalization, query keys, endpoint modules
├── auth/         # session storage, auth context, route guards
├── types/        # DTOs mirroring the backend contract
├── hooks/        # TanStack Query hooks and mutations
├── domain/       # labels, error copy, permissions, formatting, validation, file rules
├── lib/          # blob download helper
├── components/   # ui primitives, layout and feature components
└── pages/        # route containers
```

All Russian copy lives in `src/domain/labels.ts` and `src/domain/errors.ts`.

## Delivery phases

* **Phase 1 (functional MVP)** — implemented: full API coverage, the app shell and the Teams screen close to the reference design, all other screens functional and consistent.
* **Phase 2 (visual rebuild)** — a styling pass over `src/components/**` and page class names only. It must not change `src/api`, `src/hooks`, `src/auth`, `src/domain` or `src/types`. If a visual change needs different data, that is a spec change first.

## Enabled routes

| Route | Screen |
| --- | --- |
| `/login`, `/register` | Authentication |
| `/teams` | Teams list, create/join dialog |
| `/teams/:teamId` | Team workspace, channel overview |
| `/teams/:teamId/settings` | Rename, invite code, members, delete |
| `/teams/:teamId/channels/:channelId` | Channel feed with posts and assignments tabs |
| `/teams/:teamId/channels/:channelId/posts/:postId` | Post detail and comments |
| `/teams/:teamId/channels/:channelId/assignments/:assignmentId` | Assignment detail, own submission, review table |
| `/files` | My files |
| `/admin/users` | User management (Admin only) |

The global «Задания» entry in the sidebar is a disabled placeholder («скоро») because the API exposes assignments only per channel.