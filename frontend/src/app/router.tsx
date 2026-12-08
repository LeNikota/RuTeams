import { Navigate, createBrowserRouter } from 'react-router-dom'
import { RequireAuth } from '@/auth/guards'
import { LoginPage } from '@/pages/auth/LoginPage'
import { RegisterPage } from '@/pages/auth/RegisterPage'
import { NotFoundPage } from '@/pages/misc/NotFoundPage'
import { ru } from '@/domain/labels'

function PlaceholderPage({ title }: { title: string }) {
  return (
    <div className="min-h-screen bg-navy-950 px-4 py-10">
      <div className="mx-auto max-w-4xl rounded-[28px] bg-surface p-8 shadow-xl">
        <h1 className="text-2xl font-semibold text-ink-900">{title}</h1>
        <p className="mt-2 text-sm text-ink-600">{ru.misc.comingSoon}</p>
      </div>
    </div>
  )
}

const teamsPlaceholder = (
  <RequireAuth>
    <PlaceholderPage title={ru.teams.title} />
  </RequireAuth>
)

const filesPlaceholder = (
  <RequireAuth>
    <PlaceholderPage title={ru.files.title} />
  </RequireAuth>
)

const adminUsersPlaceholder = (
  <RequireAuth>
    <PlaceholderPage title={ru.admin.title} />
  </RequireAuth>
)

export const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  { path: '/register', element: <RegisterPage /> },
  { path: '/', element: <Navigate to="/teams" replace /> },
  { path: '/teams', element: teamsPlaceholder },
  { path: '/files', element: filesPlaceholder },
  { path: '/admin/users', element: adminUsersPlaceholder },
  { path: '*', element: <NotFoundPage /> },
])