# RuTeams Frontend — Step-by-Step Implementation Plan

Read `docs/frontend-spec.md` first; it is the source of truth for scope, routing, layering and copy. Read `docs/backend-spec.md` for the API contract. This plan is self-contained: every step lists exact files, type names, hook names, component props, endpoints, acceptance criteria and the commit message. Execute steps strictly in order, one step per session, then `/clear`.

## How to execute a step

1. Read this file, `docs/frontend-spec.md` and the referenced backend routes.
2. Create/modify only the files listed in the step (plus files required to keep the build green).
3. Never write comments (`//`, `/* */`, `{/* */}`) in `src`.
4. Run `npm run build` in `frontend/` — it must end with `vite build` success and 0 TypeScript errors.
5. Check off the step (`- [ ]` → `- [x]`), run `git status`, stage only the files of this step, commit with the step's message.
6. Do not start the next step until this one is committed.

## Global rules

* Stack: React 19 + TypeScript 5.9 (`strict`, `noUnusedLocals`, `noUnusedParameters`, `verbatimModuleSyntax`) + Vite 7 + Tailwind CSS 4 (`@tailwindcss/vite`, `@theme` tokens) + React Router 7 (`createBrowserRouter`) + TanStack Query 5 + Axios + Lucide React.
* Layering (hard): `types` ← `api` ← `hooks` ← `pages`; `domain` is pure; `components/**` receive data and callbacks as props and never import `api`, `hooks` or `auth`. Only `src/app/AppShellContainer.tsx` wires auth into the shell.
* All Russian copy lives in `src/domain/labels.ts` and `src/domain/errors.ts`.
* Enums are string unions matching the server exactly: `'User' | 'Admin'`, `'Member' | 'Owner'`, `'NotStarted' | 'OnReview' | 'NeedsRevision' | 'Completed'`.
* Pagination: `page` from 1, `pageSize` 20. `totalPages` computed client-side.
* Dates: display via `Intl.DateTimeFormat('ru-RU')`; inputs are `datetime-local`, converted with `toISOString()`.
* Downloads use `filesApi.download` + `saveBlob`; never a bare `<a href>` to `/api/files/{id}`.
* No mock data, no fake endpoints, no decorative controls for non-API features.
* Forbidden commits: `.env*` (except `.env.example`), `dist/`, `node_modules/`.

## Environment

* Node 20+, npm 10+.
* API runs at `http://localhost:5080` (`backend/src/RuTeams.Api/Properties/launchSettings.json`). The API has no CORS policy, so the Vite dev proxy is mandatory: `/api` and `/health` → `http://localhost:5080`.
* `frontend/.env.example` documents `VITE_API_BASE_URL` (empty by default).

## Target file tree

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
    │   └── endpoints/
    │       ├── auth.ts
    │       ├── adminUsers.ts
    │       ├── teams.ts
    │       ├── members.ts
    │       ├── channels.ts
    │       ├── posts.ts
    │       ├── assignments.ts
    │       ├── submissions.ts
    │       ├── comments.ts
    │       └── files.ts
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
    │   │   ├── Button.tsx
    │   │   ├── IconButton.tsx
    │   │   ├── TextField.tsx
    │   │   ├── TextArea.tsx
    │   │   ├── SelectField.tsx
    │   │   ├── Modal.tsx
    │   │   ├── Tabs.tsx
    │   │   ├── Badge.tsx
    │   │   ├── Avatar.tsx
    │   │   ├── Card.tsx
    │   │   ├── EmptyState.tsx
    │   │   ├── ErrorState.tsx
    │   │   ├── LoadingState.tsx
    │   │   ├── Pagination.tsx
    │   │   └── ConfirmDialog.tsx
    │   ├── feedback/ToastProvider.tsx
    │   ├── layout/AppShell.tsx
    │   ├── layout/Sidebar.tsx
    │   ├── layout/UserMenu.tsx
    │   ├── files/AttachmentList.tsx
    │   ├── files/FilePicker.tsx
    │   ├── teams/TeamCard.tsx
    │   ├── teams/TeamAccessDialog.tsx
    │   ├── channels/ChannelList.tsx
    │   ├── channels/ChannelFormDialog.tsx
    │   ├── members/MemberList.tsx
    │   ├── members/MemberAddDialog.tsx
    │   ├── members/TransferOwnershipDialog.tsx
    │   ├── posts/PostCard.tsx
    │   ├── posts/PostEditorDialog.tsx
    │   ├── comments/CommentList.tsx
    │   ├── comments/CommentItem.tsx
    │   ├── comments/CommentComposer.tsx
    │   ├── assignments/AssignmentCard.tsx
    │   ├── assignments/AssignmentEditorDialog.tsx
    │   └── submissions/
    │       ├── SubmissionStatusPanel.tsx
    │       ├── SubmitWorkDialog.tsx
    │       ├── SubmissionsTable.tsx
    │       ├── GradeDialog.tsx
    │       └── ReturnDialog.tsx
    └── pages/
        ├── auth/LoginPage.tsx
        ├── auth/RegisterPage.tsx
        ├── teams/TeamsPage.tsx
        ├── teams/TeamLayout.tsx
        ├── teams/TeamOverviewPage.tsx
        ├── teams/TeamSettingsPage.tsx
        ├── channels/ChannelPage.tsx
        ├── posts/PostDetailPage.tsx
        ├── assignments/AssignmentDetailPage.tsx
        ├── files/MyFilesPage.tsx
        ├── admin/AdminUsersPage.tsx
        ├── misc/ComingSoonPage.tsx
        └── misc/NotFoundPage.tsx
```

---

# Steps

## Step checklist

- [x] Step 1: Scaffold the Vite app, tooling and design tokens
- [x] Step 2: Types, API core and domain helpers
- [x] Step 3: Authentication — session, context, guards, login and registration
- [x] Step 4: App shell, sidebar, navigation and placeholder routes
- [x] Step 5: Files — upload, download, attachments and «Мои файлы»
- [x] Step 6: Teams list and create/join dialog
- [x] Step 7: Team workspace — layout, channels, overview, settings and members
- [ ] Step 8: Posts — feed, editor, post detail and post comments
- [ ] Step 9: Assignments — list, editor, detail, discussion and student submission
- [ ] Step 10: Instructor review — submissions table, grading and return
- [ ] Step 11: Final sweep, README and full build verification

---

## Step 1: Scaffold the Vite app, tooling and design tokens

**Files:** `frontend/package.json`, `frontend/package-lock.json` (generated), `frontend/index.html`, `frontend/vite.config.ts`, `frontend/tsconfig.json`, `frontend/tsconfig.app.json`, `frontend/tsconfig.node.json`, `frontend/.gitignore`, `frontend/.env.example`, `frontend/src/main.tsx`, `frontend/src/vite-env.d.ts`, `frontend/src/styles/index.css`, `frontend/src/app/App.tsx`.

**Do:**

1. `cd frontend && npm create vite@latest . -- --template react-ts` (directory contains only `AGENTS.md`; keep it). Remove template files `src/App.css`, `src/index.css`, `src/assets/react.svg`, `public/vite.svg`, and the template content of `src/App.tsx`.
2. Install: `npm i react-router-dom @tanstack/react-query axios lucide-react` and `npm i -D tailwindcss @tailwindcss/vite`.
3. `vite.config.ts`: plugins `react()` and `tailwindcss()`; `server.port = 5173`; `server.proxy` for `/api` and `/health` to `http://localhost:5080` with `changeOrigin: true`.
4. `tsconfig.app.json`: `strict`, `noUnusedLocals`, `noUnusedParameters`, `noFallthroughCasesInSwitch`, `verbatimModuleSyntax`, `erasableSyntaxOnly`, `paths` alias `@/*` → `./src/*`; matching alias in `vite.config.ts` `resolve.alias` using `fileURLToPath(new URL('./src', import.meta.url))`.
5. `index.html`: `<html lang="ru">`, title «RuTeams», body class from tokens; no external fonts.
6. `src/styles/index.css`: `@import "tailwindcss";` then `@theme` with tokens from `docs/frontend-spec.md` §10.1 (`--color-navy-950/900/800`, `--color-primary-600/700/50`, `--color-surface`, `--color-canvas`, `--color-ink-900/600`, `--color-line`, `--color-success`, `--color-warning`, `--color-danger`), `--font-sans: Inter, system-ui, -apple-system, "Segoe UI", sans-serif`. Add `body { @apply bg-navy-950 text-ink-900 font-sans antialiased; }` and `#root { min-height: 100vh; }`.
7. `src/app/App.tsx`: temporary `export function App() { return <div className="p-8 text-white">RuTeams</div> }`.
8. `src/main.tsx`: import `./styles/index.css`, render `<App />` into `#root` under `<StrictMode>`.
9. `.gitignore`: `node_modules`, `dist`, `.env`, `.env.local`, `*.local`, `.DS_Store`.
10. `.env.example`: `VITE_API_BASE_URL=` with a line explaining it stays empty because the dev proxy handles `/api`.

**Acceptance:** `npm run build` succeeds; `npm run dev` shows the navy page; `git status` shows only `frontend/` scaffold files.

**Commit:** `feat(frontend-init): scaffold vite react app with tailwind tokens and api proxy`

---

## Step 2: Types, API core and domain helpers

**Files:** `src/types/{api,paging,auth,team,channel,post,comment,assignment,submission,file}.ts`, `src/api/http.ts`, `src/api/errors.ts`, `src/api/queryKeys.ts`, `src/api/endpoints/{auth,adminUsers,teams,members,channels,posts,assignments,submissions,comments,files}.ts`, `src/domain/{labels,permissions,format,validation,fileRules,errors}.ts`, `src/auth/session.ts`, `src/lib/saveBlob.ts`.

**Types (exact shapes, mirror the backend DTOs):**

* `types/api.ts`: `UserRole`, `TeamRole`, `SubmissionStatus` unions; `ApiErrorBody { code: string; message: string; errors?: Record<string, string[]> }`.
* `types/paging.ts`: `PagedResult<T> { items: T[]; page: number; pageSize: number; totalCount: number }`; `PageQuery { page: number; pageSize: number }`; `pageTotalPages(paged)` helper.
* `types/auth.ts`: `UserSummaryDto { id, displayName, email }`; `UserDto { id, email, displayName, role: UserRole, createdAtUtc }`; `AuthResponse { token, expiresAtUtc, user }`; `LoginRequest`; `RegisterRequest`; `ChangeRoleRequest { role: UserRole }`.
* `types/team.ts`: `TeamDto { id, name, inviteCode: string | null, myRole: TeamRole | null, memberCount, createdAtUtc }`; `TeamMemberDto { userId, displayName, email, role: TeamRole, joinedAtUtc }`; `CreateTeamRequest`, `UpdateTeamRequest { name }`; `JoinTeamRequest { inviteCode }`; `AddMemberRequest { userId }`; `TransferOwnershipRequest { newOwnerUserId }`; `InviteCodeResponse { inviteCode }`.
* `types/channel.ts`: `ChannelDto { id, teamId, name, createdAtUtc }`; `CreateChannelRequest`, `UpdateChannelRequest { name }`.
* `types/file.ts`: `FileDto { id, originalName, contentType, sizeBytes, uploadedByUserId, isAttached, createdAtUtc }`.
* `types/post.ts`: `PostDto { id, channelId, author, title, content, files: FileDto[], commentsCount, createdAtUtc, updatedAtUtc }`; `CreatePostRequest`, `UpdatePostRequest { title, content, fileIds: string[] }`.
* `types/comment.ts`: `CommentDto { id, author, content, postId: string | null, assignmentId: string | null, files, createdAtUtc, updatedAtUtc }`; `CreateCommentRequest { content, fileIds }`; `UpdateCommentRequest { content }`.
* `types/assignment.ts`: `AssignmentDto { id, channelId, author, title, description, deadlineUtc: string | null, files, myStatus: SubmissionStatus, submissionCount, createdAtUtc, updatedAtUtc }`; `CreateAssignmentRequest`, `UpdateAssignmentRequest { title, description, deadlineUtc: string | null, fileIds }`.
* `types/submission.ts`: `SubmissionDto { assignmentId, student: UserSummaryDto, status: SubmissionStatus, statusBeforeReview: SubmissionStatus | null, comment, files, submittedAtUtc, grade: number | null, reviewComment: string | null, reviewedAtUtc: string | null, isLate }`; `SubmitAssignmentRequest { comment, fileIds }`; `GradeSubmissionRequest { grade, comment: string | null }`; `ReturnForRevisionRequest { comment }`.

**API core:**

* `src/api/http.ts`: `export const http = axios.create({ baseURL: import.meta.env.VITE_API_BASE_URL ?? '' })`; request interceptor reads `getStoredSession()` from `src/auth/session.ts`, clears an expired session, otherwise sets `Authorization`; response interceptor on `401` dispatches `window.dispatchEvent(new Event('ruteams:unauthorized'))`. Export `export async function request<T>(config: AxiosRequestConfig): Promise<T>` that returns `response.data`.
* `src/api/errors.ts`: `export class ApiError extends Error { status: number; code: string; errors?: Record<string, string[]> }`; `export function toApiError(error: unknown): ApiError` mapping Axios errors (network → `status 0`, `code 'NetworkError'`) and parsing `ApiErrorBody`.
* `src/api/queryKeys.ts`: object with functions exactly as in `docs/frontend-spec.md` §8.
* Endpoint modules, exact signatures:
  * `authApi.register(body)`, `.login(body)`, `.me()`.
  * `adminUsersApi.list({ page, pageSize, search })`, `.changeRole(userId, body)`.
  * `teamsApi.list({ page, pageSize })`, `.create(body)`, `.get(teamId)`, `.update(teamId, body)`, `.remove(teamId)`, `.join(body)`, `.regenerateInviteCode(teamId)`.
  * `membersApi.list(teamId, { page, pageSize })`, `.add(teamId, body)`, `.remove(teamId, userId)`, `.transferOwnership(teamId, body)`.
  * `channelsApi.list(teamId, { page, pageSize })`, `.create(teamId, body)`, `.get(channelId)`, `.update(channelId, body)`, `.remove(channelId)`.
  * `postsApi.list(channelId, { page, pageSize })`, `.create(channelId, body)`, `.get(postId)`, `.update(postId, body)`, `.remove(postId)`.
  * `assignmentsApi.list(channelId, { page, pageSize })`, `.create(channelId, body)`, `.get(assignmentId)`, `.update(assignmentId, body)`, `.remove(assignmentId)`.
  * `submissionsApi.list(assignmentId, { page, pageSize, status? })`, `.mine(assignmentId)`, `.submit(assignmentId, body)`, `.withdraw(assignmentId)`, `.grade(assignmentId, studentId, body)`, `.returnForRevision(assignmentId, studentId, body)`.
  * `commentsApi.listForPost(postId, { page, pageSize })`, `.createForPost(postId, body)`, `.listForAssignment(assignmentId, { page, pageSize })`, `.createForAssignment(assignmentId, body)`, `.update(commentId, body)`, `.remove(commentId)`.
  * `filesApi.upload(file: File, onProgress?: (percent: number) => void)` using `FormData` with field `file` and `onUploadProgress`; `.download(fileId)` → `Blob` with `responseType: 'blob'`; `.metadata(fileId)`; `.mine({ page, pageSize })`.
* `src/auth/session.ts`: `STORAGE_KEY = 'ruteams.session'`; `StoredSession { token, expiresAtUtc }`; `getStoredSession()`, `saveSession(response: AuthResponse)`, `clearSession()`, `isExpired(session)`. No React imports.
* `src/lib/saveBlob.ts`: `export function saveBlob(blob: Blob, fileName: string): void` creating an object URL, a temporary anchor, `URL.revokeObjectURL`.

**Domain:**

* `src/domain/labels.ts`: `roleLabel(role)`, `teamRoleLabel(role)`, `submissionStatusLabel(status)`, `statusTone(status): 'neutral' | 'info' | 'warning' | 'success'`, `pluralizeMembers(count)`, plus a `ru` object with every static UI string used later (nav, buttons, empty states, confirmations). Keep the strings exactly as in `docs/frontend-spec.md` §12 and §9.
* `src/domain/permissions.ts`: the functions listed in `docs/frontend-spec.md` §2, pure, typed with `UserDto | null` and `TeamDto | null`.
* `src/domain/format.ts`: `formatDate(iso)`, `formatDateTime(iso)`, `formatFileSize(bytes)`, `toDatetimeLocal(iso)`, `fromDatetimeLocal(value): string | null`, `initials(displayName)`.
* `src/domain/validation.ts`: `validateEmail`, `validateDisplayName`, `validatePassword`, `validatePasswordConfirmation`, `validateRequired(value, label)`, `validateMaxLength(value, max, label)`, `validateInviteCode`, `validateGrade(value)`, returning `string | null`. Lengths mirror the backend.
* `src/domain/fileRules.ts`: `MAX_FILE_SIZE_BYTES = 10 * 1024 * 1024`, `MAX_ATTACHMENTS = 10`, `BLOCKED_EXTENSIONS` from `docs/backend-spec.md` §3.7, `validateFile(file): string | null`, `validateFileSelection(files): string | null`.
* `src/domain/errors.ts`: `errorMessage(error: unknown): string` using the dictionary in `docs/frontend-spec.md` §12; `fieldErrors(error: unknown): Record<string, string>` flattening `ApiError.errors` to the first message per field.

**Acceptance:** `npm run build` passes; no imports from `api`/`hooks`/`auth` inside `src/domain`; `rg "from '@/hooks|from '@/api" src/domain` returns nothing.

**Commit:** `feat(frontend-core): add api client, dto types, query keys and domain helpers`

---

## Step 3: Authentication — session, context, guards, login and registration

**Files:** `src/auth/AuthContext.tsx`, `src/auth/guards.tsx`, `src/app/queryClient.ts`, `src/app/App.tsx` (replace), `src/app/router.tsx`, `src/pages/auth/LoginPage.tsx`, `src/pages/auth/RegisterPage.tsx`, `src/pages/misc/NotFoundPage.tsx`, `src/components/ui/{Button,TextField,LoadingState,ErrorState}.tsx`, `src/main.tsx` (add providers).

**Do:**

* `queryClient.ts`: `new QueryClient({ defaultOptions: { queries: { staleTime: 30_000, retry: 1, refetchOnWindowFocus: false }, mutations: { retry: 0 } } })`.
* `AuthContext.tsx`: `AuthStatus = 'loading' | 'authenticated' | 'anonymous' | 'error'`; value `{ status, user, login, register, logout, retry }` exactly as in spec §6. Boot effect: read session → expired/missing → `anonymous`; else `authApi.me()`; `401` → clear + `anonymous`; other errors → `error`. Listen for `ruteams:unauthorized` to clear session and query cache. `login`/`register` call the API, `saveSession`, set `user`, `queryClient.clear()`.
* `guards.tsx`: `RequireAuth` (spinner → redirect `/login` with `state.from` → error panel with «Повторить»); `RequireAdmin` («Недостаточно прав» panel).
* `router.tsx`: `createBrowserRouter` with routes `/login`, `/register`, `/` → `Navigate to="/teams"`, `*` → `NotFoundPage`; placeholders for `/teams`, `/files`, `/admin/users` rendering `<div>Раздел в разработке</div>` until later steps.
* `App.tsx`: `QueryClientProvider` → `AuthProvider` → `RouterProvider`. `ToastProvider` is added in Step 4; pages in this step use inline error banners only.
* `LoginPage`: centered card on navy background, brand «RuTeams», fields `email`, `password`, submit «Войти», link «Регистрация». Controlled state; client validation via `domain/validation`; server errors: `400` field errors under inputs, `401` banner «Неверный email или пароль.», other via `errorMessage`. Disable submit while pending. On success `navigate(from ?? '/teams', { replace: true })`.
* `RegisterPage`: fields `email`, `displayName`, `password`, `passwordConfirmation`; rules from `validation.ts`; `409` banner «Пользователь с таким email уже существует.»; success → same navigation as login.
* `LoadingState` (spinner + optional label), `ErrorState` (`message`, `onRetry?`), `Button` (`variant: 'primary' | 'secondary' | 'ghost' | 'danger'`, `size: 'sm' | 'md'`, `isLoading`, `fullWidth`), `TextField` (`label`, `error`, `hint`, native input props via spread).

**Acceptance:** `npm run build` passes; visiting `/teams` while anonymous redirects to `/login`; logging in stores `ruteams.session`; `/health` proxy reachable through `npm run dev`.

**Commit:** `feat(auth): add session handling, auth context and login/registration pages`

---

## Step 4: App shell, sidebar, navigation and placeholder routes

**Files:** `src/components/layout/AppShell.tsx`, `Sidebar.tsx`, `UserMenu.tsx`, `src/components/ui/{Avatar,IconButton,Modal,Badge,Card,EmptyState,ConfirmDialog,Tabs,Pagination}.tsx`, `src/components/feedback/ToastProvider.tsx`, `src/app/navigation.ts`, `src/app/AppShellContainer.tsx`, `src/app/router.tsx`, `src/pages/misc/ComingSoonPage.tsx`, `src/pages/misc/NotFoundPage.tsx`, `src/app/App.tsx`.

**Do:**

* `navigation.ts`: `NavItem { label, to, icon: LucideIcon, disabled?: boolean, badge?: string, adminOnly?: boolean }`; `buildNavItems(isAdmin)` → «Команды» `/teams`, «Задания» `/assignments` `disabled: true`, `badge: 'скоро'`, «Мои файлы» `/files`, «Пользователи» `/admin/users` `adminOnly: true`.
* `AppShell`: props `{ user, navItems, onLogout, children }`. Navy page background; sidebar ~280 px with brand «RuTeams» («Ru» white, «Teams» primary), nav, `UserMenu`; main surface `bg-surface rounded-[28px] p-6 lg:p-8 min-h-[calc(100vh-3rem)] m-3 lg:m-6 shadow-xl`.
* `Sidebar`: props `{ items, activePath, onNavigate }`; active item pill `bg-navy-800`, icon `text-primary-600`, label white; disabled item renders `<span>` with `opacity-60` and a «скоро» badge; no `<a>` for disabled.
* `UserMenu`: props `{ user, onLogout }`; pill with initials avatar, name, role label, chevron; dropdown with «Выйти». Closes on outside click and `Escape`.
* `AppShellContainer`: reads `useAuth()`, builds nav via `buildNavItems(user.role === 'Admin')`, renders `AppShell` inside `RequireAuth`; logout clears and navigates to `/login`.
* `ToastProvider`: context `{ push(message, tone?: 'info' | 'success' | 'error') }`, `useToast()`; fixed bottom-right stack, auto-dismiss 4 s, close button.
* `Modal`: `{ open, title, onClose, children, footer? }` with overlay, `role="dialog"`, `aria-modal`, `Escape` close, scroll lock.
* `Tabs`: `{ items: { value, label }[], value, onChange }`, button group with active underline/pill.
* `Pagination`: `{ page, pageSize, totalCount, onChange }` rendering «Назад» / «Страница X из Y · N всего» / «Вперёд», disabled at bounds.
* `Badge`: `{ tone: 'neutral' | 'info' | 'success' | 'warning' | 'danger', children }`.
* Router: wrap authenticated routes in a layout route using `AppShellContainer` + `<Outlet/>`; add `/assignments` → `ComingSoonPage` («Раздел „Задания" появится позже. Пока задания доступны внутри каналов.»); `NotFoundPage` with link «К командам».
* `App.tsx`: wrap in `ToastProvider`.

**Acceptance:** `npm run build` passes; authenticated shell matches the reference layout (navy sidebar, rounded white surface, blue active nav, user chip); «Задания» is disabled with «скоро»; `/files` and `/admin/users` render placeholders; `RequireAdmin` blocks non-Admins.

**Commit:** `feat(shell): add app shell, sidebar, user menu and shared ui primitives`

---

## Step 5: Files — upload, download, attachments and «Мои файлы»

**Files:** `src/hooks/useFiles.ts`, `src/components/files/AttachmentList.tsx`, `src/components/files/FilePicker.tsx`, `src/pages/files/MyFilesPage.tsx`, `src/app/router.tsx`.

**Do:**

* `useFiles.ts`:
  * `useMyFilesQuery(page, pageSize = 20)` → `useQuery({ queryKey: queryKeys.myFiles(page), queryFn: () => filesApi.mine({ page, pageSize }) })`.
  * `useUploadFile()` → `useMutation({ mutationFn: (file: File) => filesApi.upload(file), onSuccess: invalidate ['files','mine'] })`.
  * `useDownloadFile()` → `useMutation({ mutationFn: ({ id, name }) => filesApi.download(id).then(blob => saveBlob(blob, name)) })`.
* `AttachmentList`: props `{ files: FileDto[], onDownload: (file: FileDto) => void, isDownloading?: boolean }`; chips with `Paperclip`, name, `formatFileSize`, download icon; empty → nothing.
* `FilePicker`: props `{ files: FileDto[], onUploaded: (file: FileDto) => void, onRemove: (fileId: string) => void, disabled? }`; hidden `<input type="file">` + drop zone; validates with `domain/fileRules` before upload (toast error), uploads immediately via a callback `onUpload: (file: File) => Promise<FileDto>` passed from the page; shows staged chips with remove; enforces `MAX_ATTACHMENTS`.
* `MyFilesPage`: header «Мои файлы», upload area (button «Загрузить файл»), table/cards: name, size, uploaded date, badge «Прикреплён» / «Не прикреплён» (`isAttached`), download button; `Pagination`; empty state «У вас пока нет файлов.», error state.
* Router: `/files` → `MyFilesPage` inside the shell.

**Acceptance:** upload a file → appears in the list after invalidation; download saves with the original name; a >10 MB or blocked-extension file is rejected client-side with a Russian message; `npm run build` passes.

**Commit:** `feat(files): add file upload, download and my-files page`

---

## Step 6: Teams list and create/join dialog

**Files:** `src/hooks/useTeams.ts`, `src/components/teams/TeamCard.tsx`, `src/components/teams/TeamAccessDialog.tsx`, `src/pages/teams/TeamsPage.tsx`, `src/app/router.tsx`.

**Do:**

* `useTeams.ts`: `useTeamsQuery(page)`; `useTeamQuery(teamId)`; `useCreateTeam()`, `useJoinTeam()`, `useUpdateTeam(teamId)`, `useDeleteTeam()`, `useRegenerateInviteCode(teamId)` with the invalidation matrix from spec §8.
* `TeamCard`: props `{ team, onOpen }`; icon tile (`Users` in `primary-50`), name, `pluralizeMembers(memberCount)`, role badge when `myRole`; whole card is a button navigating to `/teams/{id}`.
* `TeamAccessDialog`: props `{ open, onClose, onCreate(name): Promise<void>, onJoin(code): Promise<void> }`; tabs «Создать команду» / «Присоединиться по коду»; name 1–100; code exactly 8 chars auto-uppercased; inline errors from `ApiError` (`InviteCodeInvalid`, `AlreadyMember`); closes on success.
* `TeamsPage`: container — `useTeamsQuery(page)`, header «Команды», user chip is in the shell already, primary button «Присоединиться или создать команду», divider, responsive grid `sm:grid-cols-2 xl:grid-cols-3`; loading skeletons, empty state «Пока нет команд. Создайте первую или присоединитесь по коду.», error state; `Pagination`. Create → `useCreateTeam` then navigate to `/teams/{id}`; join → `useJoinTeam` then navigate to `/teams/{id}`; toasts on success/error.
* Router: `/teams` → `TeamsPage`.

**Acceptance:** `npm run build` passes; the page visually matches the reference (dark sidebar, white rounded surface, blue primary button, card grid with member pills); create and join both navigate into the new team; `409`/`404` join errors show Russian copy.

**Commit:** `feat(teams): add teams list, team cards and create/join dialog`

---

## Step 7: Team workspace — layout, channels, overview, settings and members

**Files:** `src/hooks/useMembers.ts`, `src/hooks/useChannels.ts`, `src/components/channels/ChannelList.tsx`, `src/components/channels/ChannelFormDialog.tsx`, `src/components/members/MemberList.tsx`, `src/components/members/MemberAddDialog.tsx`, `src/components/members/TransferOwnershipDialog.tsx`, `src/pages/teams/TeamLayout.tsx`, `src/pages/teams/TeamOverviewPage.tsx`, `src/pages/teams/TeamSettingsPage.tsx`, `src/app/router.tsx`.

**Do:**

* `useMembers.ts`: `useMembersQuery(teamId, page)`; `useAddMember(teamId)`, `useRemoveMember(teamId)`, `useTransferOwnership(teamId)`.
* `useChannels.ts`: `useChannelsQuery(teamId, page = 1, pageSize = 100)`; `useChannelQuery(channelId)`; `useCreateChannel(teamId)`, `useUpdateChannel(teamId)`, `useDeleteChannel(teamId)`.
* `ChannelList`: props `{ channels, activeChannelId, canManage, onCreate, onEdit, onDelete, onOpen }`; list with `Hash` icon; «+ Канал» for managers; per-item menu with «Переименовать»/«Удалить» (confirm).
* `ChannelFormDialog`: `{ open, mode: 'create' | 'edit', initialName?, onSubmit(name), onClose }`; 1–100 chars; `409 ChannelNameTaken` inline «Канал с таким названием уже существует.».
* `MemberList`: props `{ members, canManage, currentUserId, ownerUserId, onAdd, onRemove, onTransfer, page, pageSize, totalCount, onPageChange }`; avatar, name, email, role badge, joined date; remove disabled for self and the current Owner; actions «Добавить по ID», «Передать владение» for managers.
* `MemberAddDialog`: GUID input with hint «Обычно участники присоединяются по коду приглашения»; client GUID regex; errors `409 AlreadyMember`, `404 UserNotFound`.
* `TransferOwnershipDialog`: member `SelectField` (from `pageSize=100`), confirm text «Вы передадите права владельца и станете участником.»; `409 OwnerAlreadyAssigned` surfaced.
* `TeamLayout`: container — `useTeamQuery`, `useChannelsQuery`; renders team name, role badge, member count, `ChannelList`, «Настройки команды» (managers), back link «Все команды»; `<Outlet context={{ team, channels }} />`; redirects to `/teams` on `404`/`403` with a toast.
* `TeamOverviewPage`: channel cards linking to `/teams/{teamId}/channels/{channelId}`, invite code card for managers with copy button, member count; empty channels state.
* `TeamSettingsPage`: rename form (`PUT`), invite code display + «Скопировать» + «Обновить код» (confirm, `POST .../invite-code/regenerate`), delete team (confirm dialog, `DELETE`, navigate `/teams`), `MemberList` with dialogs, `Pagination`.
* Router: `/teams/:teamId` → `TeamLayout` with index `TeamOverviewPage` and child `settings` → `TeamSettingsPage`.

**Acceptance:** `npm run build` passes; channels create/rename/delete work; member add/remove/transfer work and respect permissions; settings actions are hidden for non-managers and blocked with `403` copy if reached; invite code is shown only when the API returns it.

**Commit:** `feat(team-workspace): add team layout, channels, settings and member management`

---

## Step 8: Posts — feed, editor, post detail and post comments

**Files:** `src/hooks/usePosts.ts`, `src/hooks/useComments.ts`, `src/components/posts/PostCard.tsx`, `src/components/posts/PostEditorDialog.tsx`, `src/components/comments/CommentList.tsx`, `src/components/comments/CommentItem.tsx`, `src/components/comments/CommentComposer.tsx`, `src/pages/channels/ChannelPage.tsx`, `src/pages/posts/PostDetailPage.tsx`, `src/app/router.tsx`.

**Do:**

* `usePosts.ts`: `usePostsQuery(channelId, page)`; `usePostQuery(postId)`; `useCreatePost(channelId)`, `useUpdatePost(channelId, postId)`, `useDeletePost(channelId)`.
* `useComments.ts`: `usePostCommentsQuery(postId)` as `useInfiniteQuery` (`initialPageParam: 1`, `getNextPageParam` while `page < totalPages`); `useAssignmentCommentsQuery(assignmentId)` the same; `useCreatePostComment(postId)`, `useCreateAssignmentComment(assignmentId)`, `useUpdateComment()`, `useDeleteComment()` with invalidation of `['comments']` and the parent post.
* `PostCard`: props `{ post, canEdit, onOpen, onEdit, onDelete }`; author avatar + name + `formatDateTime`, title, content clamped to 4 lines (`line-clamp-4`), `AttachmentList`, comments count with `MessageSquare`.
* `PostEditorDialog`: `{ open, mode, initial?, onClose, onSubmit({ title, content, fileIds }) }`; title 1–200, content 1–10000 (textarea, counter), `FilePicker` wired to `useUploadFile`; submit disabled while uploading.
* `CommentItem`: `{ comment, canEdit, isEditing, onStartEdit, onCancelEdit, onSave(content), onDelete }`; inline edit textarea (1–2000), delete with confirm.
* `CommentComposer`: `{ onSubmit({ content, fileIds }), isSubmitting }`; textarea 1–2000, `FilePicker`, «Отправить».
* `CommentList`: `{ comments, totalCount, hasNextPage, isFetchingNextPage, onLoadMore, renderItem }` — presentational, renders `CommentItem` via a render prop; «Показать ещё».
* `ChannelPage`: container — `useChannelQuery`, `usePostsQuery` / `useAssignmentsQuery` by `?tab=posts|assignments` (default `posts`); header with channel name, manager menu (rename/delete), `Tabs`; posts tab with «Новая публикация» and `PostCard` grid/list + `Pagination`; assignments tab placeholder until Step 9 (render «Задания» heading only); `useSearchParams` keeps the tab.
* `PostDetailPage`: container — post body, `AttachmentList`, edit/delete for allowed users, comments (infinite list + composer); back link to the channel.
* Router: `/teams/:teamId/channels/:channelId` → `ChannelPage`; `/teams/:teamId/channels/:channelId/posts/:postId` → `PostDetailPage`; both inside `TeamLayout`.

**Acceptance:** `npm run build` passes; posts create/edit/delete work with attachments; comments load with «Показать ещё», create/edit/delete work; non-authors do not see edit/delete for others' posts unless Owner/Admin; `403`/`409` produce Russian toasts.

**Commit:** `feat(posts): add channel feed, post editor and post comments`

---

## Step 9: Assignments — list, editor, detail, discussion and student submission

**Files:** `src/hooks/useAssignments.ts`, `src/hooks/useSubmissions.ts`, `src/components/assignments/AssignmentCard.tsx`, `src/components/assignments/AssignmentEditorDialog.tsx`, `src/components/submissions/SubmissionStatusPanel.tsx`, `src/components/submissions/SubmitWorkDialog.tsx`, `src/pages/assignments/AssignmentDetailPage.tsx`, `src/pages/channels/ChannelPage.tsx`, `src/app/router.tsx`.

**Do:**

* `useAssignments.ts`: `useAssignmentsQuery(channelId, page)`; `useAssignmentQuery(assignmentId)`; `useCreateAssignment(channelId)`, `useUpdateAssignment(assignmentId)`, `useDeleteAssignment(channelId)`.
* `useSubmissions.ts` (student part): `useMySubmissionQuery(assignmentId)`; `useSubmitWork(assignmentId)`, `useWithdrawSubmission(assignmentId)`.
* `AssignmentCard`: `{ assignment, canManage, onOpen, onEdit, onDelete }`; title, `formatDateTime(deadlineUtc)` or «Без срока», «N сдали», `Badge` with `submissionStatusLabel(myStatus)` and `statusTone`.
* `AssignmentEditorDialog`: `{ open, mode, initial?, onClose, onSubmit({ title, description, deadlineUtc, fileIds }) }`; title 1–200, description 1–10000, optional `datetime-local` deadline, `FilePicker`.
* `SubmissionStatusPanel`: `{ submission, canSubmit, isSubmitting, onOpenSubmit, onWithdraw }`; shows status badge, «Просрочено» when `isLate`, submitted date, comment, files, grade (`Оценка: N`) and review comment; actions: `NotStarted` → «Сдать работу»; `NeedsRevision`/`Completed` → «Отправить повторно»; `OnReview` → «Отозвать работу» (confirm). Never treat a `NotStarted` response as an error.
* `SubmitWorkDialog`: `{ open, mode: 'submit' | 'resubmit', onClose, onSubmit({ comment, fileIds }) }`; comment 0–2000, `FilePicker`.
* `ChannelPage`: replace the assignments placeholder with `useAssignmentsQuery` list, «Новое задание» for managers, `Pagination`, empty state «Заданий пока нет.».
* `AssignmentDetailPage`: container — assignment body, attachments, deadline, manager actions (edit/delete), `SubmissionStatusPanel` for members, assignment discussion (`useAssignmentCommentsQuery` + composer).
* Router: `/teams/:teamId/channels/:channelId/assignments/:assignmentId` → `AssignmentDetailPage`.

**Acceptance:** `npm run build` passes; assignment CRUD works for managers; a student can submit, sees `OnReview`, withdraws and returns to the previous status; a resubmit after `NeedsRevision` works; deadline shows in `ru-RU`; `409 InvalidStatusTransition` shows «Работа уже находится на проверке.».

**Commit:** `feat(assignments): add assignment management, detail view and student submissions`

---

## Step 10: Instructor review — submissions table, grading and return

**Files:** `src/hooks/useSubmissions.ts`, `src/components/submissions/SubmissionsTable.tsx`, `src/components/submissions/GradeDialog.tsx`, `src/components/submissions/ReturnDialog.tsx`, `src/pages/assignments/AssignmentDetailPage.tsx`.

**Do:**

* Extend `useSubmissions.ts`: `useSubmissionsQuery(assignmentId, page, status?)`; `useGradeSubmission(assignmentId)`; `useReturnSubmission(assignmentId)`.
* `SubmissionsTable`: `{ submissions, status, onStatusChange, page, pageSize, totalCount, onPageChange, canGrade, currentUserId, isAdmin, onGrade, onReturn }`; filter `SelectField` «Все / На проверке / На доработке / Выполнено» mapped to `undefined | 'OnReview' | 'NeedsRevision' | 'Completed'`; columns «Студент», «Отправлено», «Просрочено», «Оценка», «Действия»; actions visible only for `status === 'OnReview'`; grade hidden when `submission.student.id === currentUserId && !isAdmin`.
* `GradeDialog`: `{ open, studentName, onClose, onSubmit({ grade, comment }) }`; grade `1–5` numeric select/segmented, comment optional ≤2000.
* `ReturnDialog`: `{ open, studentName, onClose, onSubmit({ comment }) }`; required 1–2000.
* `AssignmentDetailPage`: render `SubmissionsTable` for `canReviewSubmissions(team, user)`; wire dialogs, invalidation, success toasts «Оценка выставлена.», «Работа возвращена на доработку.»; errors `403 CannotGradeOwnSubmission`, `409 InvalidStatusTransition`.
* The team is available via `useOutletContext` from `TeamLayout` or a `useTeamQuery(teamId)` call in the page; use one source consistently.

**Acceptance:** `npm run build` passes; the submissions list filters by status and paginates; grading and returning update the row after invalidation; the reviewer's own row has no grade action unless Admin; the student panel reflects the new status.

**Commit:** `feat(review): add submissions table, grading and return-for-revision dialogs`

---

## Step 11: Final sweep, README and full build verification

**Files:** `frontend/README.md`, `frontend/AGENTS.md` (only if the two-phase wording needs adjustment), any file needing small fixes, `docs/frontend-spec.md` (only if implementation revealed a spec gap).

**Do:**

* Sweep: no comments in `src`, no `any`, no unused files, no leftover placeholder text, every route reachable, every button wired to a real endpoint or removed.
* Verify the layering: `rg "from '@/hooks|from '@/api|from '@/auth" src/components` returns nothing.
* Verify Russian copy is centralized: no hard-coded Russian strings inside `src/components` other than those imported from `domain/labels.ts` and `domain/errors.ts`.
* `README.md`: stack, prerequisites (Node 20+, running API on `:5080`), install, `npm run dev`, `npm run build`, environment (`VITE_API_BASE_URL`), dev proxy explanation, Phase 1/Phase 2 note, link to `docs/frontend-spec.md`.
* Update `frontend/PLAN.md` checklist to all `[x]`.
* Run `npm run build`, `git status`, commit.

**Acceptance:** `npm run build` passes with 0 errors; `git status` shows only intended files; no `.env`, `dist/` or `node_modules/` staged; the app runs against the live API end to end (register → create team → channel → post → assignment → submit → grade).

**Commit:** `docs(frontend): add frontend readme and finalize mvp plan`
