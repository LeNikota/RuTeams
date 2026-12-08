import { Navigate, createBrowserRouter } from 'react-router-dom'
import { AppShellContainer } from '@/app/AppShellContainer'
import { RequireAdmin } from '@/auth/guards'
import { ComingSoonPage } from '@/pages/misc/ComingSoonPage'
import { LoginPage } from '@/pages/auth/LoginPage'
import { RegisterPage } from '@/pages/auth/RegisterPage'
import { NotFoundPage } from '@/pages/misc/NotFoundPage'
import { MyFilesPage } from '@/pages/files/MyFilesPage'
import { TeamsPage } from '@/pages/teams/TeamsPage'
import { TeamLayout } from '@/pages/teams/TeamLayout'
import { TeamOverviewPage } from '@/pages/teams/TeamOverviewPage'
import { TeamSettingsPage } from '@/pages/teams/TeamSettingsPage'
import { ChannelPage } from '@/pages/channels/ChannelPage'
import { PostDetailPage } from '@/pages/posts/PostDetailPage'
import { AssignmentDetailPage } from '@/pages/assignments/AssignmentDetailPage'
import { ru } from '@/domain/labels'

function PlaceholderPage({ title }: { title: string }) {
  return (
    <div>
      <h1 className="text-3xl font-semibold text-ink-900">{title}</h1>
      <div className="mt-6 rounded-2xl border border-dashed border-line bg-canvas/60 px-6 py-12 text-center">
        <p className="text-sm text-ink-600">{ru.misc.comingSoon}</p>
      </div>
    </div>
  )
}

export const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  { path: '/register', element: <RegisterPage /> },
  {
    path: '/',
    element: <AppShellContainer />,
    children: [
      { index: true, element: <Navigate to="/teams" replace /> },
      { path: 'teams', element: <TeamsPage /> },
      {
        path: 'teams/:teamId',
        element: <TeamLayout />,
        children: [
          { index: true, element: <TeamOverviewPage /> },
          { path: 'settings', element: <TeamSettingsPage /> },
          {
            path: 'channels/:channelId',
            element: <ChannelPage />,
          },
          {
            path: 'channels/:channelId/posts/:postId',
            element: <PostDetailPage />,
          },
          {
            path: 'channels/:channelId/assignments/:assignmentId',
            element: <AssignmentDetailPage />,
          },
        ],
      },
      { path: 'assignments', element: <ComingSoonPage title={ru.nav.assignments} /> },
      { path: 'files', element: <MyFilesPage /> },
      {
        path: 'admin/users',
        element: (
          <RequireAdmin>
            <PlaceholderPage title={ru.admin.title} />
          </RequireAdmin>
        ),
      },
    ],
  },
  { path: '*', element: <NotFoundPage /> },
])