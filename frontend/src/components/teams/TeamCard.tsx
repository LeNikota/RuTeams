import { Users } from 'lucide-react'
import { Badge } from '@/components/ui/Badge'
import { pluralizeMembers, teamRoleLabel } from '@/domain/labels'
import type { TeamDto } from '@/types/team'

export interface TeamCardProps {
  team: TeamDto
  onOpen: (team: TeamDto) => void
}

export function TeamCard({ team, onOpen }: TeamCardProps) {
  return (
    <button
      type="button"
      onClick={() => onOpen(team)}
      className="group flex w-full flex-col gap-5 rounded-2xl border border-line bg-surface p-5 text-left transition hover:border-primary-600/40 hover:shadow-lg focus:outline-none focus:ring-2 focus:ring-primary-50"
    >
      <span className="flex items-start justify-between gap-3">
        <span className="inline-flex h-12 w-12 items-center justify-center rounded-2xl bg-primary-50 text-primary-700">
          <Users className="h-5 w-5" aria-hidden="true" />
        </span>
        {team.myRole ? (
          <Badge tone={team.myRole === 'Owner' ? 'info' : 'neutral'}>
            {teamRoleLabel(team.myRole)}
          </Badge>
        ) : null}
      </span>
      <span className="block">
        <span className="block truncate text-lg font-medium text-ink-900 transition group-hover:text-primary-700">
          {team.name}
        </span>
        <span className="mt-1 inline-flex w-fit items-center rounded-full bg-canvas px-3 py-1 text-xs text-ink-600">
          {pluralizeMembers(team.memberCount)}
        </span>
      </span>
    </button>
  )
}