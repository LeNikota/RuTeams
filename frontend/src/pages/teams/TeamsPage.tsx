import { useState } from 'react'
import { Plus } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { useCreateTeam, useJoinTeam, useTeamsQuery } from '@/hooks/useTeams'
import { useToast } from '@/components/feedback/ToastProvider'
import { TeamAccessDialog } from '@/components/teams/TeamAccessDialog'
import { TeamCard } from '@/components/teams/TeamCard'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { Pagination } from '@/components/ui/Pagination'
import { ru } from '@/domain/labels'

const PAGE_SIZE = 20

export function TeamsPage() {
  const [page, setPage] = useState(1)
  const [isDialogOpen, setIsDialogOpen] = useState(false)
  const { data, isLoading, isError, refetch } = useTeamsQuery(page, PAGE_SIZE)
  const createTeam = useCreateTeam()
  const joinTeam = useJoinTeam()
  const navigate = useNavigate()
  const { push } = useToast()

  async function handleCreate(name: string) {
    const team = await createTeam.mutateAsync({ name })
    push(ru.teams.created, 'success')
    navigate(`/teams/${team.id}`)
  }

  async function handleJoin(code: string) {
    const team = await joinTeam.mutateAsync({ inviteCode: code })
    push(ru.teams.joined, 'success')
    navigate(`/teams/${team.id}`)
  }

  const teams = data?.items ?? []
  const totalCount = data?.totalCount ?? 0

  return (
    <div className="mx-auto max-w-6xl">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-3xl font-semibold text-ink-900">{ru.teams.title}</h1>
        <Button onClick={() => setIsDialogOpen(true)}>
          <Plus className="h-4 w-4" aria-hidden="true" />
          {ru.teams.accessButton}
        </Button>
      </div>

      <div className="mt-6 border-t border-line pt-6">
        {isLoading ? (
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3">
            {Array.from({ length: 6 }).map((_, index) => (
              <div
                key={index}
                className="h-40 animate-pulse rounded-2xl border border-line bg-canvas"
              />
            ))}
          </div>
        ) : isError ? (
          <ErrorState message={ru.misc.pageError} onRetry={() => void refetch()} />
        ) : teams.length === 0 ? (
          <EmptyState
            title={ru.teams.empty}
            action={
              <Button variant="secondary" onClick={() => setIsDialogOpen(true)}>
                {ru.teams.accessButton}
              </Button>
            }
          />
        ) : (
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-3">
            {teams.map((team) => (
              <TeamCard key={team.id} team={team} onOpen={() => navigate(`/teams/${team.id}`)} />
            ))}
          </div>
        )}
      </div>

      {teams.length > 0 ? (
        <div className="mt-6">
          <Pagination page={page} pageSize={PAGE_SIZE} totalCount={totalCount} onChange={setPage} />
        </div>
      ) : null}

      <TeamAccessDialog
        open={isDialogOpen}
        onClose={() => setIsDialogOpen(false)}
        onCreate={handleCreate}
        onJoin={handleJoin}
      />
    </div>
  )
}