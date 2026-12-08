import { useState } from 'react'
import { Check, Copy, Hash, Users } from 'lucide-react'
import { useNavigate, useParams } from 'react-router-dom'
import { useToast } from '@/components/feedback/ToastProvider'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { EmptyState } from '@/components/ui/EmptyState'
import { ru } from '@/domain/labels'
import { canManageTeam } from '@/domain/permissions'
import { useTeamOutlet } from '@/pages/teams/TeamLayout'

export function TeamOverviewPage() {
  const { teamId = '' } = useParams()
  const { team, channels, user } = useTeamOutlet()
  const navigate = useNavigate()
  const { push } = useToast()
  const [isCopied, setIsCopied] = useState(false)

  const canManage = canManageTeam(team, user)

  async function handleCopy(code: string) {
    try {
      await navigator.clipboard.writeText(code)
      setIsCopied(true)
      push(ru.common.copied, 'success')
      window.setTimeout(() => setIsCopied(false), 2000)
    } catch {
      push(ru.misc.copyFailed, 'error')
    }
  }

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-2xl font-semibold text-ink-900">{ru.teams.overviewTitle}</h2>
        <p className="mt-1 text-sm text-ink-600">{ru.teams.overviewSubtitle}</p>
      </div>

      {canManage && team.inviteCode ? (
        <Card className="flex flex-wrap items-center justify-between gap-4 bg-primary-50">
          <div>
            <p className="text-sm font-medium text-ink-900">{ru.teams.inviteCode}</p>
            <p className="mt-1 text-xs text-ink-600">{ru.teams.inviteCodeHint}</p>
          </div>
          <div className="flex items-center gap-2">
            <code className="rounded-xl border border-line bg-surface px-4 py-2 font-mono text-lg tracking-widest text-ink-900">
              {team.inviteCode}
            </code>
            <Button variant="secondary" onClick={() => void handleCopy(team.inviteCode ?? '')}>
              {isCopied ? (
                <Check className="h-4 w-4" aria-hidden="true" />
              ) : (
                <Copy className="h-4 w-4" aria-hidden="true" />
              )}
              {ru.teams.copyCode}
            </Button>
          </div>
        </Card>
      ) : null}

      <section>
        <div className="flex items-center justify-between gap-3">
          <h3 className="text-lg font-medium text-ink-900">{ru.channels.title}</h3>
          <span className="inline-flex items-center gap-1.5 rounded-full bg-canvas px-3 py-1 text-xs text-ink-600">
            <Users className="h-3.5 w-3.5" aria-hidden="true" />
            {team.memberCount}
          </span>
        </div>

        {channels.length === 0 ? (
          <div className="mt-4">
            <EmptyState title={ru.teams.noChannels} />
          </div>
        ) : (
          <div className="mt-4 grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3">
            {channels.map((channel) => (
              <button
                key={channel.id}
                type="button"
                onClick={() => navigate(`/teams/${teamId}/channels/${channel.id}`)}
                className="group flex flex-col gap-4 rounded-2xl border border-line bg-surface p-5 text-left transition hover:border-primary-600/40 hover:shadow-lg focus:outline-none focus:ring-2 focus:ring-primary-50"
              >
                <span className="inline-flex h-11 w-11 items-center justify-center rounded-2xl bg-primary-50 text-primary-700">
                  <Hash className="h-5 w-5" aria-hidden="true" />
                </span>
                <span className="truncate text-lg font-medium text-ink-900 transition group-hover:text-primary-700">
                  {channel.name}
                </span>
              </button>
            ))}
          </div>
        )}
      </section>
    </div>
  )
}
