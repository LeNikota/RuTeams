import { useEffect, useRef, useState } from 'react'
import { ArrowLeft, Settings } from 'lucide-react'
import { Link, Outlet, useMatch, useNavigate, useOutletContext, useParams } from 'react-router-dom'
import { useAuth } from '@/auth/AuthContext'
import { useToast } from '@/components/feedback/ToastProvider'
import { ChannelFormDialog } from '@/components/channels/ChannelFormDialog'
import { ChannelList } from '@/components/channels/ChannelList'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { ErrorState } from '@/components/ui/ErrorState'
import { LoadingState } from '@/components/ui/LoadingState'
import { useChannelsQuery, useCreateChannel, useDeleteChannel, useUpdateChannel } from '@/hooks/useChannels'
import { useTeamQuery } from '@/hooks/useTeams'
import { toApiError } from '@/api/errors'
import { errorMessage } from '@/domain/errors'
import { pluralizeMembers, ru, teamRoleLabel } from '@/domain/labels'
import { canManageChannels } from '@/domain/permissions'
import type { ChannelDto } from '@/types/channel'
import type { TeamDto } from '@/types/team'
import type { UserDto } from '@/types/auth'

export interface TeamOutletContext {
  team: TeamDto
  channels: ChannelDto[]
  user: UserDto | null
}

export function useTeamOutlet(): TeamOutletContext {
  return useOutletContext<TeamOutletContext>()
}

type ChannelDialogState = { mode: 'create' } | { mode: 'edit'; channel: ChannelDto } | null

export function TeamLayout() {
  const { teamId = '' } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const { push } = useToast()
  const channelMatch = useMatch('/teams/:teamId/channels/:channelId/*')

  const teamQuery = useTeamQuery(teamId)
  const channelsQuery = useChannelsQuery(teamId)
  const createChannel = useCreateChannel(teamId)
  const updateChannel = useUpdateChannel(teamId)
  const deleteChannel = useDeleteChannel(teamId)

  const [channelDialog, setChannelDialog] = useState<ChannelDialogState>(null)
  const [channelToDelete, setChannelToDelete] = useState<ChannelDto | null>(null)
  const hasRedirected = useRef(false)

  const teamError = teamQuery.error ? toApiError(teamQuery.error) : null
  const isAccessDenied = teamError?.status === 404 || teamError?.status === 403

  useEffect(() => {
    if (!isAccessDenied || hasRedirected.current) return
    hasRedirected.current = true
    push(errorMessage(teamError), 'error')
    navigate('/teams', { replace: true })
  }, [isAccessDenied, teamError, navigate, push])

  const team = teamQuery.data
  const channels = channelsQuery.data?.items ?? []
  const canManage = canManageChannels(team ?? null, user)

  if (teamQuery.isLoading) {
    return <LoadingState label={ru.common.loading} />
  }

  if (isAccessDenied) {
    return null
  }

  if (teamQuery.isError || !team) {
    return (
      <ErrorState message={ru.misc.pageError} onRetry={() => void teamQuery.refetch()} />
    )
  }

  async function handleChannelSubmit(name: string) {
    if (channelDialog?.mode === 'edit') {
      await updateChannel.mutateAsync({ channelId: channelDialog.channel.id, body: { name } })
      push(ru.channels.renamed, 'success')
      return
    }
    await createChannel.mutateAsync({ name })
    push(ru.channels.created, 'success')
  }

  async function handleChannelDelete() {
    if (!channelToDelete) return
    try {
      await deleteChannel.mutateAsync(channelToDelete.id)
      push(ru.channels.deleted, 'success')
      setChannelToDelete(null)
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  const activeChannelId = channelMatch?.params.channelId

  return (
    <div className="flex flex-col gap-6 lg:flex-row">
      <aside className="w-full shrink-0 lg:w-64">
        <Link
          to="/teams"
          className="inline-flex items-center gap-1.5 text-sm text-ink-600 transition hover:text-ink-900"
        >
          <ArrowLeft className="h-4 w-4" aria-hidden="true" />
          {ru.teams.allTeams}
        </Link>

        <div className="mt-4">
          <h1 className="truncate text-xl font-semibold text-ink-900">{team.name}</h1>
          <div className="mt-1 flex flex-wrap items-center gap-2 text-xs text-ink-600">
            {team.myRole ? <span>{teamRoleLabel(team.myRole)}</span> : null}
            <span>·</span>
            <span>{pluralizeMembers(team.memberCount)}</span>
          </div>
        </div>

        <div className="mt-5">
          {channelsQuery.isLoading ? (
            <LoadingState label={ru.common.loading} />
          ) : channelsQuery.isError ? (
            <ErrorState message={ru.misc.pageError} onRetry={() => void channelsQuery.refetch()} />
          ) : (
            <ChannelList
              channels={channels}
              activeChannelId={activeChannelId}
              canManage={canManage}
              onCreate={() => setChannelDialog({ mode: 'create' })}
              onEdit={(channel) => setChannelDialog({ mode: 'edit', channel })}
              onDelete={(channel) => setChannelToDelete(channel)}
              onOpen={(channel) => navigate(`/teams/${teamId}/channels/${channel.id}`)}
            />
          )}
        </div>

        {canManage ? (
          <Link
            to={`/teams/${teamId}/settings`}
            className="mt-6 inline-flex items-center gap-2 rounded-xl border border-line px-3 py-2 text-sm font-medium text-ink-900 transition hover:bg-canvas"
          >
            <Settings className="h-4 w-4 text-ink-600" aria-hidden="true" />
            {ru.teams.settings}
          </Link>
        ) : null}
      </aside>

      <div className="min-w-0 flex-1">
        <Outlet context={{ team, channels, user } satisfies TeamOutletContext} />
      </div>

      <ChannelFormDialog
        open={channelDialog !== null}
        mode={channelDialog?.mode ?? 'create'}
        initialName={channelDialog?.mode === 'edit' ? channelDialog.channel.name : ''}
        onSubmit={handleChannelSubmit}
        onClose={() => setChannelDialog(null)}
      />

      <ConfirmDialog
        open={channelToDelete !== null}
        title={ru.channels.delete}
        description={ru.channels.deleteConfirm}
        confirmLabel={ru.common.delete}
        isConfirming={deleteChannel.isPending}
        onConfirm={() => void handleChannelDelete()}
        onClose={() => setChannelToDelete(null)}
      />
    </div>
  )
}
