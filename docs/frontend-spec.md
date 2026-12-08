# Technical Specification: RuTeams (Front-end Web App)

## 1. General Information and Technology Stack

* **Project Name:** RuTeams
* **Purpose:** Web client for team and channel collaboration: teams and members, channels, posts, assignments, submissions and grading, comments, and file attachments.
* **Scope of this document:** the MVP front end built strictly on the existing API in `docs/backend-spec.md`. Every network call in this document maps to a real route; anything without a route is listed as deferred in §11.
* **Delivery model:** two phases.
  * **Phase 1 (functional MVP):** full API coverage, app shell and Teams page close to the reference design, other screens functional and consistent. All data access, hooks, permissions and formatting are final in this phase.
  * **Phase 2 (visual rebuild):** a styling pass over presentational components only. Phase 2 must not require changes to `src/api`, `src/hooks`, `src/auth`, `src/domain`, or `src/types`.

### 1.1. Stack

| Concern | Choice | Notes |
|---|---|---|
| UI library | React 19 | Function components only |
| Language | TypeScript 5.9, `strict` | `noUnusedLocals`, `noUnusedParameters`, `verbatimModuleSyntax` |
| Build tool | Vite 7 | `@vitejs/plugin-react`, dev server on `:5173` |
| Styling | Tailwind CSS 4 | `@tailwindcss/vite`, CSS-first `@theme` tokens, no `tailwind.config.js` |
| Routing | React Router 7 | `createBrowserRouter`, nested routes, `useSearchParams` for tabs |
| Server state | TanStack Query 5 | Query keys factory, explicit invalidation, `useInfiniteQuery` for comments |
| HTTP | Axios | Single instance, bearer interceptor, normalized `ApiError` |
| Icons | Lucide React | Tree-shaken named imports |
| Forms | Controlled React state + `src/domain/validation.ts` | No form library; client rules mirror backend lengths only |
| Tests | None in MVP | Verification is `npm run build`; Vitest is deferred to Phase 2 |

**Why this stack:** Vite + React + TypeScript is the lowest-friction SPA setup for a small team; Tailwind tokens make the Phase 2 visual pass a class-name exercise; TanStack Query removes hand-written loading/error/cache code; React Router 7 gives nested layouts that match the team → channel → post hierarchy; Axios gives one place for bearer injection and error normalization. No UI kit is used so Phase 2 can restyle without fighting third-party styles.

### 1.2. Non-goals

Server-side rendering, offline mode, real-time updates (no WebSocket endpoint), i18n framework, dark theme, mobile native app, unit/e2e tests in Phase 1.

## 2. Roles, Statuses and UI Gating

* **Global roles:** `User`, `Admin`.
* **Team roles:** `Member`, `Owner` (`TeamDto.myRole`; `null` for an Admin who is not a member).
* **Submission statuses:** `NotStarted`, `OnReview`, `NeedsRevision`, `Completed`.
* The server is always authoritative. The UI hides or disables actions as a convenience only; every hidden action is still protected by a `403`/`409` path in the UI.

| UI capability | Rule |
|---|---|
| Admin navigation item «Пользователи» | `user.role === 'Admin'` |
| Team settings, invite code, channel CRUD | `isAdmin` or `team.myRole === 'Owner'` |
| Members: add, remove, transfer | `isAdmin` or `team.myRole === 'Owner'`; remove is disabled for self and for the current Owner |
| Post/comment edit and delete | `isAdmin`, Owner, or author |
| Assignment create/edit/delete | `isAdmin` or Owner |
| Submissions list, grade, return | `isAdmin` or Owner; grade hidden when the reviewer is the submission author and not Admin |
| Submit / resubmit / withdraw | any member (including Owner); Owner also sees the review panel |
| My files | every authenticated user |

`src/domain/permissions.ts` is the only place these rules are expressed:

```
isAdmin(user)
isTeamOwner(team)
canManageTeam(team, user)
canManageMembers(team, user)
canManageChannels(team, user)
canManageAssignments(team, user)
canReviewSubmissions(team, user)
canEditPost(post, user, team)
canEditComment(comment, user, team)
canGradeSubmission(submission, user, team)
canRemoveMember(member, team, user)
```

## 3. Architecture and Layering

Dependency direction is one-way:

```
types  ←  api  ←  hooks  ←  pages
                  ↑
domain (pure)  ←  components (presentational)
```

| Layer | Path | Allowed imports | Forbidden imports |
|---|---|---|---|
| Types/DTOs | `src/types` | nothing | everything else |
| HTTP + endpoints | `src/api` | `types` | React, hooks, components |
| Session/auth | `src/auth` | `api`, `types`, `domain` | components, pages |
| Query hooks | `src/hooks` | `api`, `types`, `auth`, `domain` | components, pages |
| Domain rules | `src/domain` | `types` | React, `api`, `hooks`, `auth` |
| Presentational UI | `src/components/ui`, `src/components/layout` | `domain` (labels/format), `types` | `api`, `hooks`, `auth` |
| Feature components | `src/components/<feature>` | `ui`, `domain`, `types` | `api`, `hooks` (callbacks in, data out) |
| Pages (containers) | `src/pages` | everything | — |

Rules enforced in every step:

1. `src/components/**` never calls `useQuery`, `useMutation`, `useAuth`, or an API module. It receives data and callbacks as props.
2. `src/app/AppShellContainer.tsx` is the only place that connects the shell to `useAuth`.
3. All Russian UI copy lives in `src/domain/labels.ts` (labels, statuses, error messages). Phase 2 may restyle freely; copy stays centralized.
4. No comments (`//`, `/* */`, `{/* */}`) anywhere in `src`.
5. `src/api/endpoints/*` returns typed data and throws `ApiError`; it never formats or stores state.

## 4. Directory Structure

```
frontend/
├── .env.example
├── .gitignore
├── index.html
├── package.json
├── package-lock.json
├── tsconfig.json
├── tsconfig.app.json
├── tsconfig.node.json
├── vite.config.ts
├── README.md
├── AGENTS.md
├── PLAN.md
└── src/
    ├── main.tsx
    ├── vite-env.d.ts
    ├── styles/index.css
    ├── app/
    │   ├── App.tsx
    │   ├── router.tsx
    │   ├── queryClient.ts
    │   ├── navigation.ts
    │   └── AppShellContainer.tsx
    ├── api/
    │   ├── http.ts
    │   ├── errors.ts
    │   ├── queryKeys.ts
    │   └── endpoints/{auth,adminUsers,teams,members,channels,posts,assignments,submissions,comments,files}.ts
    ├── auth/
    │   ├── session.ts
    │   ├── AuthContext.tsx
    │   └── guards.tsx
    ├── types/
    │   ├── api.ts
    │   ├── paging.ts
    │   ├── auth.ts
    │   ├── team.ts
    │   ├── channel.ts
    │   ├── post.ts
    │   ├── comment.ts
    │   ├── assignment.ts
    │   ├── submission.ts
    │   └── file.ts
    ├── hooks/
    │   ├── useDebouncedValue.ts
    │   ├── useTeams.ts
    │   ├── useMembers.ts
    │   ├── useChannels.ts
    │   ├── usePosts.ts
    │   ├── useComments.ts
    │   ├── useAssignments.ts
    │   ├── useSubmissions.ts
    │   ├── useFiles.ts
    │   └── useAdminUsers.ts
    ├── domain/
    │   ├── labels.ts
    │   ├── permissions.ts
    │   ├── format.ts
    │   ├── validation.ts
    │   ├── fileRules.ts
    │   └── errors.ts
    ├── lib/
    │   └── saveBlob.ts
    ├── components/
    │   ├── ui/
    │   ├── feedback/ToastProvider.tsx
    │   ├── layout/{AppShell,Sidebar,UserMenu}.tsx
    │   ├── files/{AttachmentList,FilePicker}.tsx
    │   ├── teams/{TeamCard,TeamAccessDialog}.tsx
    │   ├── channels/{ChannelList,ChannelFormDialog}.tsx
    │   ├── members/{MemberList,MemberAddDialog,TransferOwnershipDialog}.tsx
    │   ├── posts/{PostCard,PostEditorDialog}.tsx
    │   ├── comments/{CommentList,CommentItem,CommentComposer}.tsx
    │   ├── assignments/{AssignmentCard,AssignmentEditorDialog}.tsx
    │   └── submissions/{SubmissionStatusPanel,SubmitWorkDialog,SubmissionsTable,GradeDialog,ReturnDialog}.tsx
    └── pages/
        ├── auth/{LoginPage,RegisterPage}.tsx
        ├── teams/{TeamsPage,TeamLayout,TeamOverviewPage,TeamSettingsPage}.tsx
        ├── channels/ChannelPage.tsx
        ├── posts/PostDetailPage.tsx
        ├── assignments/AssignmentDetailPage.tsx
        ├── files/MyFilesPage.tsx
        ├── admin/AdminUsersPage.tsx
        └── misc/{ComingSoonPage,NotFoundPage}.tsx
```

## 5. Routing Map

| Route | Page | Layout | Access | Data |
|---|---|---|---|---|
| `/login` | `LoginPage` | none | anonymous | `POST /api/auth/login` |
| `/register` | `RegisterPage` | none | anonymous | `POST /api/auth/register` |
| `/` | redirect → `/teams` | — | authenticated | — |
| `/teams` | `TeamsPage` | `AppShell` | authenticated | `GET /api/teams` |
| `/teams/:teamId` | `TeamLayout` → `TeamOverviewPage` (index) | `AppShell` | member/Admin | `GET /api/teams/{teamId}`, `GET .../channels` |
| `/teams/:teamId/settings` | `TeamSettingsPage` | `AppShell` | Owner/Admin | team, members, invite code |
| `/teams/:teamId/channels/:channelId` | `ChannelPage` (`?tab=posts\|assignments`) | `AppShell` | member/Admin | channel, posts, assignments |
| `/teams/:teamId/channels/:channelId/posts/:postId` | `PostDetailPage` | `AppShell` | member/Admin | post, comments |
| `/teams/:teamId/channels/:channelId/assignments/:assignmentId` | `AssignmentDetailPage` | `AppShell` | member/Admin | assignment, my submission, comments, submissions (Owner/Admin) |
| `/files` | `MyFilesPage` | `AppShell` | authenticated | `GET /api/files/mine` |
| `/assignments` | `ComingSoonPage` («Задания») | `AppShell` | authenticated | none (disabled nav item) |
| `/admin/users` | `AdminUsersPage` | `AppShell` | Admin | `GET /api/admin/users`, `PUT .../role` |
| `*` | `NotFoundPage` | none | any | none |

Navigation sidebar items: «Команды» (`/teams`), «Задания» (disabled, label «скоро»), «Мои файлы» (`/files`), «Пользователи» (`/admin/users`, Admin only).

## 6. Session and Authentication

* Token storage: `localStorage` key `ruteams.session` holding `{ token, expiresAtUtc }`. `UserDto` is not persisted; it is fetched from `GET /api/auth/me` on boot.
* Boot sequence: `AuthProvider` reads the session; missing or expired (`expiresAtUtc <= now`) → clear and `status = 'anonymous'`; otherwise `GET /api/auth/me` → `status = 'authenticated'` with `user`; any `401` → clear and `anonymous`; network error → `status = 'error'` with a retry action.
* `AuthContext` value: `{ status: 'loading' | 'authenticated' | 'anonymous' | 'error', user, login(email, password), register(email, displayName, password), logout(), retry() }`.
* `login`/`register` store the returned `AuthResponse`, set `user`, and return `void`; they throw `ApiError` so forms can render `400` field errors, `401`, and `409`.
* `logout()` clears storage, clears the TanStack Query cache, and navigates to `/login`.
* A global `401` from any request dispatches `ruteams:unauthorized`; `AuthProvider` listens, clears the session and cache, and shows the login route.
* `RequireAuth` renders a full-page spinner while `loading`, redirects to `/login` (preserving `location.state.from`) when `anonymous`, and an error panel with retry when `error`.
* `RequireAdmin` renders a Russian «Недостаточно прав» panel for non-Admins.
* Expiry is checked before each request in the Axios request interceptor; an expired token is cleared and the request proceeds without `Authorization`, which yields `401` and a clean logout.

## 7. API Client Conventions

* Base URL: `import.meta.env.VITE_API_BASE_URL ?? ''`. Development uses a Vite proxy: `/api` and `/health` → `http://localhost:5080` (the API has no CORS policy; the proxy is mandatory in dev). Production serves the SPA behind the same origin or a reverse proxy.
* One Axios instance in `src/api/http.ts`; request interceptor adds `Authorization: Bearer <token>`; response interceptor normalizes failures into `ApiError` and never unwraps success bodies.
* `ApiError`: `{ status: number, code: string, message: string, errors?: Record<string, string[]> }`. Network failure → `status = 0`, `code = 'NetworkError'`. Body parsing follows the backend error contract `{ code, message, errors? }`.
* Endpoint modules are thin typed functions, e.g. `teamsApi.list({ page, pageSize })`, `postsApi.create(channelId, body)`. They accept and return plain DTOs only.
* Dates: backend returns UTC ISO strings. Display via `Intl.DateTimeFormat('ru-RU')` in `src/domain/format.ts`; inputs use `datetime-local` and convert with `new Date(value).toISOString()`. Empty deadline → `null`.
* Pagination: `page` starts at 1, `pageSize` default 20 (max 100). `totalPages` is computed client-side as `Math.ceil(totalCount / pageSize)`.
* Enums are string unions in `src/types/api.ts` and match the server names exactly.
* `GET /api/files/{fileId}` requires the bearer token, so downloads go through `filesApi.download` (blob) + `saveBlob` + object URL; plain `<a href>` is never used.
* Upload is two-phase: `POST /api/files` (multipart field `file`) → `FileDto.id` → pass `fileIds` to the create/update call. Client-side pre-check: 10 MB limit, blocked extensions from `src/domain/fileRules.ts`, at most 10 attachments.

### 7.1. Known backend quirks the client must handle

* `GET /api/assignments/{assignmentId}/submissions/me` always returns `200` with a synthetic `NotStarted` DTO when no row exists. There is no `404` for "not submitted"; branch on `status`.
* `TeamDto.inviteCode` is non-null only for Owner/Admin; `myRole` is `null` for an Admin who is not a member.
* `POST /api/teams/join` returns `404 InviteCodeInvalid` for an unknown code and `409 AlreadyMember` for a duplicate join.
* `POST /api/assignments/{assignmentId}/submissions` returns `409 InvalidStatusTransition` while the submission is `OnReview`; the UI hides the submit action in that state.
* Grading your own submission returns `403 CannotGradeOwnSubmission` (Owner); hide the action for that row unless Admin.
* File `metadata` is already present in every `FileDto`; the UI does not need an extra metadata request.

## 8. Data Layer and Query Keys

`src/api/queryKeys.ts`:

```
me                          ['auth','me']
teams(page)                 ['teams',page]
team(teamId)                ['team',teamId]
members(teamId,page,size)   ['members',teamId,page,size]
channels(teamId,page)       ['channels',teamId,page]
channel(channelId)          ['channel',channelId]
posts(channelId,page)       ['posts',channelId,page]
post(postId)                ['post',postId]
postComments(postId)        ['comments','post',postId]
assignmentComments(id)      ['comments','assignment',id]
assignments(channelId,page) ['assignments',channelId,page]
assignment(assignmentId)    ['assignment',assignmentId]
submissions(id,page,status) ['submissions',id,page,status ?? 'all']
mySubmission(id)            ['submissions','me',id]
myFiles(page)               ['files','mine',page]
adminUsers(page,search)     ['admin','users',page,search ?? '']
```

Invalidation matrix:

| Mutation | Invalidate |
|---|---|
| create/update/delete team, join | `['teams']`, `['team', id]` |
| regenerate invite code | `['team', id]` |
| add/remove member, transfer ownership | `['members', teamId]`, `['team', teamId]`, `['teams']` |
| channel create/update/delete | `['channels', teamId]`, `['channel', channelId]` |
| post create/update/delete | `['posts', channelId]`, `['post', postId]` |
| comment create/update/delete | `['comments']`, `['post', postId]`, `['posts', channelId]` |
| assignment create/update/delete | `['assignments', channelId]`, `['assignment', id]` |
| submit/withdraw/grade/return | `['submissions']`, `['assignment', id]`, `['assignments']` |
| file upload | `['files','mine']` |
| admin role change | `['admin','users']` |

Defaults: `staleTime: 30_000`, `retry: 1` (no retry on `4xx`), `refetchOnWindowFocus: false`. Comments use `useInfiniteQuery` with `pageSize = 20` and «Показать ещё».

## 9. Screens

### 9.1. Auth and Account Menu

* **Login** (`/login`): card with email, password, «Войти», link «Регистрация». Client rules: email format, password required. Submit calls `authApi.login`; on success store session and navigate to `state.from` or `/teams`. Errors: `400` field errors under inputs, `401` «Неверный email или пароль.», `0` «Сервер недоступен.».
* **Register** (`/register`): email, display name, password, password confirmation (client-only). Rules mirror the backend: display name 1–50, password 8–128 with a letter and a digit, confirmation matches. `409` «Пользователь с таким email уже существует.». Success authenticates immediately.
* **Account menu** (`UserMenu` in the shell): initials avatar, display name, role label («Студент»/«Администратор»), chevron; menu with «Выйти». No profile editing or avatar upload (no endpoint).

### 9.2. Admin Users

* Route `/admin/users`, Admin only.
* Search input (debounced 300 ms) → `search`; table columns: user (name + email), role select, registration date; `Pagination` for `PagedResult`.
* Role change calls `PUT /api/admin/users/{userId}/role` and invalidates `['admin','users']`; success toast «Роль обновлена.».
* The select is disabled for the current user with the hint «Нельзя изменить свою роль.».
* Errors: `403` panel; `409 CannotDemoteLastAdmin` toast «Нельзя понизить последнего администратора.»; `409 CannotChangeOwnRole` toast; `400` inline.

### 9.3. Teams and Members

* **Teams list** (`/teams`): Figma-aligned. Header «Команды», user chip top-right, primary button «Присоединиться или создать команду», divider, responsive card grid (1/2/3 columns). Card: icon tile, team name, member count pill «N участников», role badge. Clicking a card opens `/teams/{id}`.
* **Create / join dialog** (`TeamAccessDialog`): tabs «Создать команду» (name 1–100) and «Присоединиться по коду» (8 chars, auto-uppercase). Create → `POST /api/teams`, navigate to the new team. Join → `POST /api/teams/join`; errors `404 InviteCodeInvalid` «Код приглашения недействителен.», `409 AlreadyMember` «Вы уже участник этой команды.».
* **Team layout**: sidebar column with team name, channel list, «Настройки команды» (Owner/Admin), back link «Все команды». Header shows member count and role badge.
* **Team overview** (index): channel cards linking into the channel, invite code card for Owner/Admin (copy button), member count.
* **Team settings** (`/teams/:teamId/settings`, Owner/Admin): rename (`PUT`), invite code display + copy + regenerate (`POST .../invite-code/regenerate`), delete team (confirm; `DELETE`), members section.
* **Members** (`MemberList`): paged `GET .../members`; rows with initials avatar, name, email, role badge, joined date. Owner/Admin can «Добавить по ID» (`POST .../members` with a GUID input + hint «Обычно участники присоединяются по коду приглашения»), remove (`DELETE`, disabled for self and the current Owner), and «Передать владение» (`POST .../transfer-ownership`, member picker from `pageSize=100`).
* Errors: `403 NotTeamOwner` → toast/panel; `409 CannotRemoveSelf`, `CannotRemoveOwner`, `OwnerAlreadyAssigned`, `AlreadyMember` → Russian toasts from the error dictionary.

### 9.4. Channels, Posts and Comments

* **Channel navigation**: `GET /api/teams/{teamId}/channels` in the team sidebar; create (`POST`), rename (`PUT`), delete (`DELETE`, confirm, cascades). Owner/Admin only.
* **Channel page**: header with channel name and actions; tabs «Публикации» and «Задания» via `?tab=`; default `posts`.
* **Posts feed**: paged `GET /api/channels/{channelId}/posts`; `PostCard` with author, date, title, content preview, attachment chips, comments count. «Новая публикация» opens `PostEditorDialog` (title 1–200, content 1–10000, up to 10 attachments).
* **Post editing**: author/Owner/Admin; `PUT` replaces title, content and `fileIds`; delete with confirm.
* **Post detail** (`/teams/:teamId/channels/:channelId/posts/:postId`): full content, attachments with download, comments section, edit/delete actions.
* **Comments** (`CommentList` + `CommentComposer`): infinite list for `GET /api/posts/{postId}/comments`; create with content 1–2000 + attachments; edit (content only) and delete for author/Owner/Admin. No nested threads, no reactions.
* Errors: `403` inline on the action, `409 ChannelNameTaken` inline under the name field, `404` → `ErrorState`.

### 9.5. Assignments and Submissions

* **Assignments tab**: paged `GET /api/channels/{channelId}/assignments`; `AssignmentCard` with title, deadline, «N сдали», `StatusBadge` for `myStatus`. Owner/Admin see «Новое задание» and edit/delete.
* **Assignment editor**: title 1–200, description 1–10000, optional deadline (`datetime-local` → UTC ISO), up to 10 attachments. Create/update/delete via `/api/assignments`.
* **Assignment detail**: description, deadline, attachments, discussion comments (`/api/assignments/{assignmentId}/comments`), own submission panel, and — for Owner/Admin — the submissions table.
* **Student panel** (`SubmissionStatusPanel`): status badge, submitted date, «Просрочено» when `isLate`, comment, files, grade and review comment when present.
  * `NotStarted` → «Сдать работу»; `NeedsRevision`/`Completed` → «Отправить повторно»; both open `SubmitWorkDialog` (comment 0–2000 + attachments) → `POST .../submissions`.
  * `OnReview` → «Отозвать работу» (confirm) → `DELETE .../submissions/me`.
* **Instructor table** (`SubmissionsTable`): `GET .../submissions?page&pageSize&status`; status filter «Все / На проверке / На доработке / Выполнено»; columns student, submitted date, late flag, grade, actions.
  * «Оценить» (`GradeDialog`: grade 1–5 + optional comment ≤2000) → `POST .../{studentId}/grade`.
  * «Вернуть на доработку» (`ReturnDialog`: required comment 1–2000) → `POST .../{studentId}/return`.
  * Grade is hidden for the reviewer's own submission unless Admin; `403`/`409` errors surface as Russian toasts.
* Errors: `409 InvalidStatusTransition` «Работа уже находится на проверке.», `403 CannotGradeOwnSubmission` «Нельзя оценить собственную работу.».

### 9.6. Files

* Route `/files`: upload control (click or drop), list from `GET /api/files/mine` with name, size, upload date, «Прикреплён»/«Не прикреплён» badge, download button.
* Upload → `POST /api/files` (multipart `file`), invalidate `['files','mine']`, success toast.
* Download → `filesApi.download` → `saveBlob(blob, originalName)`.
* Client pre-validation mirrors the server: ≤10 MB, blocked extensions, max 10 attachments per entity.
* Attachments appear as chips in posts, assignments, comments and submissions, with a download action; `FilePicker` stages uploads before submit and allows removal.

### 9.7. App Shell and Navigation

* `AppShell` props: `user`, `navItems`, `onLogout`, `children`. It renders the dark navy sidebar, brand «RuTeams», navigation, and the rounded light workspace surface.
* `AppShellContainer` reads `useAuth`, builds nav items from `src/app/navigation.ts` (`buildNavItems(isAdmin)`), and handles logout.
* Active item is derived from `useLocation`; the «Задания» item is rendered disabled with the «скоро» badge.
* The shell has no data queries; team/channel context is rendered by `TeamLayout` inside the workspace.

## 10. Visual Direction (Phase 1 and Phase 2 target)

Phase 1 implements the shell and the Teams page close to the reference; all other screens use the same tokens, spacing and controls but stay plain. Phase 2 restyles `src/components/**` and page class names only.

### 10.1. Tokens (`src/styles/index.css`, Tailwind 4 `@theme`)

| Token | Value | Use |
|---|---|---|
| `--color-navy-950` | `#0b1b2b` | page background edge |
| `--color-navy-900` | `#16283d` | sidebar / app background |
| `--color-navy-800` | `#1e3550` | active nav pill, hover |
| `--color-primary-600` | `#2f6bf0` | primary buttons, links, active icons |
| `--color-primary-700` | `#2557d6` | primary hover |
| `--color-primary-50` | `#eaf1fe` | icon tiles, soft badges |
| `--color-surface` | `#ffffff` | workspace surface, cards |
| `--color-canvas` | `#f1f4f8` | page background inside the surface, pills |
| `--color-ink-900` | `#0f1f33` | headings |
| `--color-ink-600` | `#5b6b80` | secondary text |
| `--color-line` | `#e3e8ef` | borders, dividers |
| `--color-success` | `#16a34a` | completed, success toasts |
| `--color-warning` | `#d97706` | needs revision, deadlines |
| `--color-danger` | `#dc2626` | destructive actions, errors |

Layout: navy background; sidebar ~280 px transparent on navy; main surface white, `rounded-[28px]`, inset with `p-6 lg:p-8`, soft shadow. Cards `rounded-2xl border border-line bg-surface p-5`. Buttons `rounded-xl`; primary blue with white text; secondary white with border; ghost transparent. Pills `rounded-full`.

Typography: `Inter, system-ui, -apple-system, 'Segoe UI', sans-serif`; page title 30–32 px semibold; card title 18 px medium; body 14–16 px; muted 13 px. Russian copy only, sentence case, no exclamation marks.

Brand: «Ru» in white, «Teams» in `primary-600`; sidebar nav icons from Lucide (`Users`, `ClipboardList`, `FolderOpen`, `UserCog`), active item with blue icon and light text on `navy-800`.

Status badges: `OnReview` blue, `NeedsRevision` amber, `Completed` green, `NotStarted` neutral. Role badges: `Owner` blue, `Member` neutral, `Admin` violet-neutral.

### 10.2. Phase 1 vs Phase 2 boundary

| Phase 1 | Phase 2 |
|---|---|
| Tokens, shell, sidebar, user menu | Visual polish, spacing, shadows, motion |
| Teams page card grid and dialogs | Full restyle of all screens against Figma/MCP snippets |
| Functional plain forms and tables | Reworked layouts, responsive refinements |
| No data-layer changes | No data-layer changes (hard rule) |

### 10.3. Excluded from the design (not API-backed)

The reference includes a global «Действия» feed, search, calendar, «Оценки», presence dots, likes. None are implemented. The sidebar shows only real destinations; «Задания» is a disabled placeholder. Do not add mock data, fake endpoints, or decorative controls that imply missing features.

## 11. Non-API Elements and Deferred Work

| Element | Status | Reason |
|---|---|---|
| Global «Задания» feed | Deferred, nav item disabled «скоро» | No cross-team assignment endpoint |
| Global search | Deferred | No search endpoint except admin users |
| «Действия» / notifications feed | Out of scope | No endpoint |
| Calendar | Out of scope | No endpoint |
| Gradebook / «Оценки» / analytics | Out of scope | Only per-submission grade exists |
| Likes / reactions | Out of scope | Not in the data model |
| Presence / online indicator | Out of scope | No presence data |
| Avatar upload / profile editing | Out of scope | No endpoint |
| Password reset | Out of scope | Not in v1 |
| Leave team | Out of scope | No endpoint |
| Submission attempt history | Out of scope | One row per student, no history |
| File preview / thumbnails | Deferred | Download-only contract |
| Real-time updates | Deferred | No WebSocket endpoint |
| Tests, i18n, dark theme | Deferred to Phase 2+ | MVP scope |

## 12. Error Copy Dictionary

`src/domain/errors.ts` resolves `ApiError` to Russian copy, falling back to HTTP status:

| Code / status | Message |
|---|---|
| `InvalidCredentials` | Неверный email или пароль. |
| `EmailAlreadyRegistered` | Пользователь с таким email уже существует. |
| `AlreadyMember` | Вы уже участник этой команды. |
| `InviteCodeInvalid` | Код приглашения недействителен. |
| `ChannelNameTaken` | Канал с таким названием уже существует. |
| `CannotRemoveSelf` | Нельзя удалить себя из команды. |
| `CannotRemoveOwner` | Сначала передайте владение командой. |
| `OwnerAlreadyAssigned` | У команды уже есть владелец. |
| `CannotChangeOwnRole` | Нельзя изменить собственную роль. |
| `CannotDemoteLastAdmin` | Нельзя понизить последнего администратора. |
| `CannotGradeOwnSubmission` | Нельзя оценить собственную работу. |
| `InvalidStatusTransition` | Работа уже находится на проверке. |
| `FileTooLarge` | Файл превышает 10 МБ. |
| `FileTypeNotAllowed` | Этот тип файла запрещён. |
| `TooManyAttachments` | Можно прикрепить не более 10 файлов. |
| `FileAlreadyAttached` | Файл уже прикреплён к другой записи. |
| `FileNotOwned` | Можно прикреплять только свои файлы. |
| `NotTeamMember` | Вы не участник этой команды. |
| `NotTeamOwner` | Действие доступно только владельцу команды. |
| `Unauthorized` / `401` | Сессия истекла. Войдите снова. |
| `Forbidden` / `403` | Недостаточно прав. |
| `*NotFound` / `404` | Запись не найдена. |
| `Validation` / `400` | Проверьте заполнение полей. |
| `409` (other) | Действие конфликтует с текущим состоянием. |
| `InternalError` / `500` | Что-то пошло не так. Попробуйте ещё раз. |
| `NetworkError` | Сервер недоступен. Проверьте подключение. |

Field errors from `400` render under the matching input; the field key mapping is `email`, `displayName`, `password`, `name`, `inviteCode`, `title`, `content`, `description`, `comment`, `grade`, `fileIds`, `userId`, `newOwnerUserId`.

## 13. Build, Environment, Quality Gates

* Node 20+, npm 10+.
* `.env.example` documents `VITE_API_BASE_URL` (empty by default; the dev proxy handles `/api`).
* Scripts: `dev`, `build` (`tsc -b && vite build`), `preview`.
* Every step ends with `npm run build` in `frontend/` (0 errors), `git status`, and a Conventional Commit.
* Forbidden: comments in code, `any` (except a justified `unknown` boundary), committed `.env*`, `dist/`, `node_modules/`.
* The build must remain warning-free; unused imports and locals fail the build by configuration.

## 14. Route → API Mapping (complete)

| API | Client method | Hook | Screen |
|---|---|---|---|
| `POST /api/auth/register` | `authApi.register` | `useAuth().register` | RegisterPage |
| `POST /api/auth/login` | `authApi.login` | `useAuth().login` | LoginPage |
| `GET /api/auth/me` | `authApi.me` | `useAuth` boot | AppShellContainer |
| `GET /api/admin/users` | `adminUsersApi.list` | `useAdminUsersQuery` | AdminUsersPage |
| `PUT /api/admin/users/{userId}/role` | `adminUsersApi.changeRole` | `useChangeUserRole` | AdminUsersPage |
| `GET /api/teams` | `teamsApi.list` | `useTeamsQuery` | TeamsPage |
| `POST /api/teams` | `teamsApi.create` | `useCreateTeam` | TeamAccessDialog |
| `GET /api/teams/{teamId}` | `teamsApi.get` | `useTeamQuery` | TeamLayout |
| `PUT /api/teams/{teamId}` | `teamsApi.update` | `useUpdateTeam` | TeamSettingsPage |
| `DELETE /api/teams/{teamId}` | `teamsApi.remove` | `useDeleteTeam` | TeamSettingsPage |
| `POST /api/teams/join` | `teamsApi.join` | `useJoinTeam` | TeamAccessDialog |
| `POST /api/teams/{teamId}/invite-code/regenerate` | `teamsApi.regenerateInviteCode` | `useRegenerateInviteCode` | TeamSettingsPage |
| `GET /api/teams/{teamId}/members` | `membersApi.list` | `useMembersQuery` | MemberList |
| `POST /api/teams/{teamId}/members` | `membersApi.add` | `useAddMember` | MemberAddDialog |
| `DELETE /api/teams/{teamId}/members/{userId}` | `membersApi.remove` | `useRemoveMember` | MemberList |
| `POST /api/teams/{teamId}/transfer-ownership` | `membersApi.transferOwnership` | `useTransferOwnership` | TransferOwnershipDialog |
| `GET /api/teams/{teamId}/channels` | `channelsApi.list` | `useChannelsQuery` | ChannelList |
| `POST /api/teams/{teamId}/channels` | `channelsApi.create` | `useCreateChannel` | ChannelFormDialog |
| `GET /api/channels/{channelId}` | `channelsApi.get` | `useChannelQuery` | ChannelPage |
| `PUT /api/channels/{channelId}` | `channelsApi.update` | `useUpdateChannel` | ChannelFormDialog |
| `DELETE /api/channels/{channelId}` | `channelsApi.remove` | `useDeleteChannel` | ChannelList |
| `GET /api/channels/{channelId}/posts` | `postsApi.list` | `usePostsQuery` | ChannelPage |
| `POST /api/channels/{channelId}/posts` | `postsApi.create` | `useCreatePost` | PostEditorDialog |
| `GET /api/posts/{postId}` | `postsApi.get` | `usePostQuery` | PostDetailPage |
| `PUT /api/posts/{postId}` | `postsApi.update` | `useUpdatePost` | PostDetailPage |
| `DELETE /api/posts/{postId}` | `postsApi.remove` | `useDeletePost` | PostCard / PostDetailPage |
| `GET /api/posts/{postId}/comments` | `commentsApi.listForPost` | `usePostCommentsQuery` | CommentList |
| `POST /api/posts/{postId}/comments` | `commentsApi.createForPost` | `useCreatePostComment` | CommentComposer |
| `GET /api/assignments/{assignmentId}/comments` | `commentsApi.listForAssignment` | `useAssignmentCommentsQuery` | AssignmentDetailPage |
| `POST /api/assignments/{assignmentId}/comments` | `commentsApi.createForAssignment` | `useCreateAssignmentComment` | AssignmentDetailPage |
| `PUT /api/comments/{commentId}` | `commentsApi.update` | `useUpdateComment` | CommentItem |
| `DELETE /api/comments/{commentId}` | `commentsApi.remove` | `useDeleteComment` | CommentItem |
| `GET /api/channels/{channelId}/assignments` | `assignmentsApi.list` | `useAssignmentsQuery` | ChannelPage |
| `POST /api/channels/{channelId}/assignments` | `assignmentsApi.create` | `useCreateAssignment` | AssignmentEditorDialog |
| `GET /api/assignments/{assignmentId}` | `assignmentsApi.get` | `useAssignmentQuery` | AssignmentDetailPage |
| `PUT /api/assignments/{assignmentId}` | `assignmentsApi.update` | `useUpdateAssignment` | AssignmentDetailPage |
| `DELETE /api/assignments/{assignmentId}` | `assignmentsApi.remove` | `useDeleteAssignment` | AssignmentDetailPage |
| `GET /api/assignments/{assignmentId}/submissions` | `submissionsApi.list` | `useSubmissionsQuery` | SubmissionsTable |
| `GET /api/assignments/{assignmentId}/submissions/me` | `submissionsApi.mine` | `useMySubmissionQuery` | SubmissionStatusPanel |
| `POST /api/assignments/{assignmentId}/submissions` | `submissionsApi.submit` | `useSubmitWork` | SubmitWorkDialog |
| `DELETE /api/assignments/{assignmentId}/submissions/me` | `submissionsApi.withdraw` | `useWithdrawSubmission` | SubmissionStatusPanel |
| `POST /api/assignments/{assignmentId}/submissions/{studentId}/grade` | `submissionsApi.grade` | `useGradeSubmission` | GradeDialog |
| `POST /api/assignments/{assignmentId}/submissions/{studentId}/return` | `submissionsApi.returnForRevision` | `useReturnSubmission` | ReturnDialog |
| `POST /api/files` | `filesApi.upload` | `useUploadFile` | FilePicker |
| `GET /api/files/{fileId}` | `filesApi.download` | `useDownloadFile` | AttachmentList |
| `GET /api/files/{fileId}/metadata` | `filesApi.metadata` | not used (FileDto already carries metadata) | — |
| `GET /api/files/mine` | `filesApi.mine` | `useMyFilesQuery` | MyFilesPage |
| `GET /health` | `healthApi.check` | not used in MVP | — |
