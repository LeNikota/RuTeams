import { UserPlus } from 'lucide-react'
import { Avatar } from '@/components/ui/Avatar'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { Pagination } from '@/components/ui/Pagination'
import { formatDate } from '@/domain/format'
import { ru, teamRoleLabel } from '@/domain/labels'
import { canRemoveMember } from '@/domain/permissions'
import type { TeamDto, TeamMemberDto } from '@/types/team'
import type { UserDto } from '@/types/auth'

export interface MemberListProps {
  members: TeamMemberDto[]
  canManage: boolean
  currentUser: UserDto | null
  team: TeamDto | null
  onAdd: () => void
  onRemove: (member: TeamMemberDto) => void
  onTransfer: (member: TeamMemberDto) => void
  page: number
  pageSize: number
  totalCount: number
  onPageChange: (page: number) => void
}

export function MemberList({
  members,
  canManage,
  currentUser,
  team,
  onAdd,
  onRemove,
  onTransfer,
  page,
  pageSize,
  totalCount,
  onPageChange,
}: MemberListProps) {
  const hasTransferCandidate = members.some((member) => member.role === 'Member')

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-lg font-medium text-ink-900">{ru.teams.membersTitle}</h2>
        {canManage ? (
          <div className="flex flex-wrap gap-2">
            <Button variant="secondary" size="sm" onClick={onAdd}>
              <UserPlus className="h-4 w-4" aria-hidden="true" />
              {ru.teams.addById}
            </Button>
            <Button
              variant="secondary"
              size="sm"
              disabled={!hasTransferCandidate}
              onClick={() => {
                const candidate = members.find((member) => member.role === 'Member')
                if (candidate) onTransfer(candidate)
              }}
            >
              {ru.teams.transferOwnership}
            </Button>
          </div>
        ) : null}
      </div>

      <ul className="divide-y divide-line overflow-hidden rounded-2xl border border-line">
        {members.map((member) => {
          const removable = canRemoveMember(member, team, currentUser)
          const canTransfer = canManage && member.role === 'Member'
          return (
            <li key={member.userId} className="flex flex-wrap items-center gap-3 px-4 py-3">
              <Avatar name={member.displayName} size="sm" />
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-medium text-ink-900">{member.displayName}</p>
                <p className="truncate text-xs text-ink-600">{member.email}</p>
              </div>
              <Badge tone={member.role === 'Owner' ? 'info' : 'neutral'}>
                {teamRoleLabel(member.role)}
              </Badge>
              <p className="w-40 text-xs text-ink-600">
                {ru.teams.joinedAt}: {formatDate(member.joinedAtUtc)}
              </p>
              {canManage ? (
                <div className="flex items-center gap-1">
                  {canTransfer ? (
                    <Button variant="ghost" size="sm" onClick={() => onTransfer(member)}>
                      {ru.teams.transferOwnership}
                    </Button>
                  ) : null}
                  <Button
                    variant="ghost"
                    size="sm"
                    className="text-danger hover:bg-danger/10 hover:text-danger"
                    disabled={!removable}
                    onClick={() => onRemove(member)}
                  >
                    {ru.teams.remove}
                  </Button>
                </div>
              ) : null}
            </li>
          )
        })}
      </ul>

      <Pagination page={page} pageSize={pageSize} totalCount={totalCount} onChange={onPageChange} />
    </div>
  )
}
