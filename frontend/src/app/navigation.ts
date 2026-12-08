import { ClipboardList, FolderOpen, UserCog, Users } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { ru } from '@/domain/labels'

export interface NavItem {
  label: string
  to: string
  icon: LucideIcon
  disabled?: boolean
  badge?: string
  adminOnly?: boolean
}

export function buildNavItems(isAdmin: boolean): NavItem[] {
  const items: NavItem[] = [
    { label: ru.nav.teams, to: '/teams', icon: Users },
    {
      label: ru.nav.assignments,
      to: '/assignments',
      icon: ClipboardList,
      disabled: true,
      badge: ru.nav.soon,
    },
    { label: ru.nav.files, to: '/files', icon: FolderOpen },
  ]

  if (isAdmin) {
    items.push({ label: ru.nav.users, to: '/admin/users', icon: UserCog, adminOnly: true })
  }

  return items
}