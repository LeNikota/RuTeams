import type { ReactNode } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { Sidebar } from '@/components/layout/Sidebar'
import { UserMenu } from '@/components/layout/UserMenu'
import { ru } from '@/domain/labels'
import type { NavItem } from '@/app/navigation'
import type { UserDto } from '@/types/auth'

export interface AppShellProps {
  user: UserDto
  navItems: NavItem[]
  onLogout: () => void
  children: ReactNode
}

export function AppShell({ user, navItems, onLogout, children }: AppShellProps) {
  const location = useLocation()
  const navigate = useNavigate()

  return (
    <div className="flex min-h-screen flex-col gap-2 bg-navy-950 lg:flex-row lg:gap-0">
      <aside className="flex shrink-0 flex-col gap-6 px-4 py-4 lg:w-[280px] lg:px-6 lg:py-6">
        <button
          type="button"
          onClick={() => navigate('/teams')}
          aria-label={`${ru.brand} — ${ru.nav.teams}`}
          className="self-start px-2 text-2xl font-semibold"
        >
          <span className="text-white">Ru</span>
          <span className="text-primary-600">Teams</span>
        </button>

        <Sidebar items={navItems} activePath={location.pathname} onNavigate={navigate} />

        <div className="mt-auto">
          <UserMenu user={user} onLogout={onLogout} />
        </div>
      </aside>

      <main className="min-w-0 flex-1">
        <div className="m-3 min-h-[calc(100vh-3rem)] rounded-[28px] bg-surface p-6 shadow-xl lg:m-6 lg:p-8">
          {children}
        </div>
      </main>
    </div>
  )
}