import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '@/auth/AuthContext'
import { ru } from '@/domain/labels'

const DEFAULT_REDIRECT = '/teams'

export function resolveRedirectPath(state: unknown, fallback: string = DEFAULT_REDIRECT): string {
  if (state && typeof state === 'object' && 'from' in state) {
    const from = (state as { from?: unknown }).from
    if (typeof from === 'string' && from.startsWith('/')) return from
  }
  return fallback
}

export function RequireAuth({ children }: { children: ReactNode }) {
  const { status, retry } = useAuth()
  const location = useLocation()

  if (status === 'loading') {
    return (
      <div className="flex min-h-screen items-center justify-center bg-navy-950 px-4">
        <div
          role="status"
          className="flex flex-col items-center gap-3 rounded-[28px] bg-surface px-10 py-8 shadow-xl"
        >
          <span
            aria-hidden="true"
            className="h-8 w-8 animate-spin rounded-full border-2 border-line border-t-primary-600"
          />
          <p className="text-sm text-ink-600">{ru.common.loading}</p>
        </div>
      </div>
    )
  }

  if (status === 'error') {
    return (
      <div className="flex min-h-screen items-center justify-center bg-navy-950 px-4">
        <div className="w-full max-w-md rounded-[28px] bg-surface p-8 text-center shadow-xl">
          <p className="text-sm text-ink-900">{ru.misc.pageError}</p>
          <button
            type="button"
            onClick={retry}
            className="mt-4 rounded-xl border border-line bg-surface px-3 py-1.5 text-sm font-medium text-ink-900 transition hover:bg-canvas"
          >
            {ru.common.retry}
          </button>
        </div>
      </div>
    )
  }

  if (status === 'anonymous') {
    return (
      <Navigate to="/login" replace state={{ from: `${location.pathname}${location.search}` }} />
    )
  }

  return <>{children}</>
}

export function RequireAdmin({ children }: { children: ReactNode }) {
  const { user } = useAuth()

  if (user?.role !== 'Admin') {
    return (
      <div className="flex min-h-screen items-center justify-center bg-navy-950 px-4">
        <div className="w-full max-w-md rounded-[28px] bg-surface p-8 text-center shadow-xl">
          <h1 className="text-xl font-semibold text-ink-900">{ru.auth.insufficientRights}</h1>
        </div>
      </div>
    )
  }

  return <>{children}</>
}