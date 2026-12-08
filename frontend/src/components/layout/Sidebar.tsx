import type { NavItem } from '@/app/navigation'
import { ru } from '@/domain/labels'

export interface SidebarProps {
  items: NavItem[]
  activePath: string
  onNavigate: (to: string) => void
}

function isActive(path: string, to: string): boolean {
  return path === to || path.startsWith(`${to}/`)
}

export function Sidebar({ items, activePath, onNavigate }: SidebarProps) {
  return (
    <nav aria-label={ru.nav.ariaLabel} className="flex flex-col gap-1">
      {items.map((item) => {
        const Icon = item.icon
        const active = isActive(activePath, item.to)

        if (item.disabled) {
          return (
            <span
              key={item.to}
              aria-disabled="true"
              className="flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium text-white/70 opacity-60"
            >
              <Icon aria-hidden="true" className="h-5 w-5" />
              <span className="flex-1">{item.label}</span>
              {item.badge ? (
                <span className="rounded-full bg-navy-800 px-2 py-0.5 text-[11px] text-white/70">
                  {item.badge}
                </span>
              ) : null}
            </span>
          )
        }

        return (
          <button
            key={item.to}
            type="button"
            aria-current={active ? 'page' : undefined}
            onClick={() => onNavigate(item.to)}
            className={`flex items-center gap-3 rounded-xl px-3 py-2.5 text-left text-sm font-medium transition ${
              active ? 'bg-navy-800 text-white' : 'text-white/70 hover:bg-navy-800 hover:text-white'
            }`}
          >
            <Icon
              aria-hidden="true"
              className={`h-5 w-5 ${active ? 'text-primary-600' : ''}`}
            />
            <span className="flex-1">{item.label}</span>
          </button>
        )
      })}
    </nav>
  )
}