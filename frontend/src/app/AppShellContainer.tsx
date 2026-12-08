import { Outlet, useNavigate } from 'react-router-dom'
import { AppShell } from '@/components/layout/AppShell'
import { buildNavItems } from '@/app/navigation'
import { useAuth } from '@/auth/AuthContext'
import { RequireAuth } from '@/auth/guards'

function ShellLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()

  if (!user) return null

  function handleLogout() {
    logout()
    navigate('/login', { replace: true })
  }

  return (
    <AppShell
      user={user}
      navItems={buildNavItems(user.role === 'Admin')}
      onLogout={handleLogout}
    >
      <Outlet />
    </AppShell>
  )
}

export function AppShellContainer() {
  return (
    <RequireAuth>
      <ShellLayout />
    </RequireAuth>
  )
}