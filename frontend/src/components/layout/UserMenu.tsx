import { useEffect, useRef, useState } from 'react'
import { ChevronDown, LogOut } from 'lucide-react'
import { Avatar } from '@/components/ui/Avatar'
import { roleLabel, ru } from '@/domain/labels'
import type { UserDto } from '@/types/auth'

export interface UserMenuProps {
  user: UserDto
  onLogout: () => void
}

export function UserMenu({ user, onLogout }: UserMenuProps) {
  const [open, setOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!open) return

    function handlePointerDown(event: MouseEvent) {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setOpen(false)
      }
    }

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') setOpen(false)
    }

    document.addEventListener('mousedown', handlePointerDown)
    document.addEventListener('keydown', handleKeyDown)

    return () => {
      document.removeEventListener('mousedown', handlePointerDown)
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [open])

  return (
    <div ref={containerRef} className="relative">
      <button
        type="button"
        aria-haspopup="menu"
        aria-expanded={open}
        onClick={() => setOpen((value) => !value)}
        className="flex w-full items-center gap-3 rounded-2xl bg-navy-900 px-3 py-2.5 text-left transition hover:bg-navy-800"
      >
        <Avatar name={user.displayName} tone="inverse" />
        <span className="min-w-0 flex-1">
          <span className="block truncate text-sm font-medium text-white">{user.displayName}</span>
          <span className="block truncate text-xs text-ink-600">{roleLabel(user.role)}</span>
        </span>
        <ChevronDown
          aria-hidden="true"
          className={`h-4 w-4 text-ink-600 transition ${open ? 'rotate-180' : ''}`}
        />
      </button>

      {open ? (
        <div
          role="menu"
          className="absolute bottom-full left-0 z-30 mb-2 w-full overflow-hidden rounded-xl border border-line bg-surface py-1 shadow-xl"
        >
          <button
            type="button"
            role="menuitem"
            onClick={() => {
              setOpen(false)
              onLogout()
            }}
            className="flex w-full items-center gap-2 px-4 py-2.5 text-left text-sm text-ink-900 transition hover:bg-canvas"
          >
            <LogOut className="h-4 w-4 text-ink-600" aria-hidden="true" />
            {ru.auth.logout}
          </button>
        </div>
      ) : null}
    </div>
  )
}