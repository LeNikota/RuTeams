import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Check, Copy, RefreshCw, Trash2 } from 'lucide-react'
import { useNavigate, useParams } from 'react-router-dom'
import { useAuth } from '@/auth/AuthContext'
import { toApiError } from '@/api/errors'
import { useToast } from '@/components/feedback/ToastProvider'
import { MemberAddDialog } from '@/components/members/MemberAddDialog'
import { MemberList } from '@/components/members/MemberList'
import { TransferOwnershipDialog } from '@/components/members/TransferOwnershipDialog'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/Card'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { ErrorState } from '@/components/ui/ErrorState'
import { LoadingState } from '@/components/ui/LoadingState'
import { TextField } from '@/components/ui/TextField'
import { useAddMember, useMembersQuery, useRemoveMember, useTransferOwnership } from '@/hooks/useMembers'
import { useDeleteTeam, useRegenerateInviteCode, useTeamQuery, useUpdateTeam } from '@/hooks/useTeams'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'
import { canManageMembers, canManageTeam } from '@/domain/permissions'
import { TEAM_NAME_MAX, validateMaxLength, validateRequired } from '@/domain/validation'
import type { TeamMemberDto } from '@/types/team'

const MEMBERS_PAGE_SIZE = 20
const TRANSFER_OPTIONS_PAGE_SIZE = 100

const RENAME_FORM_ID = 'team-rename-form'

export function TeamSettingsPage() {
  const { teamId = '' } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const { push } = useToast()

  const teamQuery = useTeamQuery(teamId)
  const [membersPage, setMembersPage] = useState(1)
  const membersQuery = useMembersQuery(teamId, membersPage, MEMBERS_PAGE_SIZE)
  const transferOptionsQuery = useMembersQuery(teamId, 1, TRANSFER_OPTIONS_PAGE_SIZE)

  const updateTeam = useUpdateTeam(teamId)
  const deleteTeam = useDeleteTeam()
  const regenerateCode = useRegenerateInviteCode(teamId)
  const addMember = useAddMember(teamId)
  const removeMember = useRemoveMember(teamId)
  const transferOwnership = useTransferOwnership(teamId)

  const [name, setName] = useState('')
  const [nameError, setNameError] = useState<string | undefined>()
  const [isCopied, setIsCopied] = useState(false)
  const [isRegenerateOpen, setIsRegenerateOpen] = useState(false)
  const [isDeleteOpen, setIsDeleteOpen] = useState(false)
  const [isAddOpen, setIsAddOpen] = useState(false)
  const [memberToRemove, setMemberToRemove] = useState<TeamMemberDto | null>(null)
  const [transferTarget, setTransferTarget] = useState<TeamMemberDto | null>(null)

  const team = teamQuery.data
  const canManage = canManageTeam(team ?? null, user)

  useEffect(() => {
    if (team) setName(team.name)
  }, [team])

  async function handleRename(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const error =
      validateRequired(name, ru.teams.name) ?? validateMaxLength(name, TEAM_NAME_MAX, ru.teams.name)
    setNameError(error ?? undefined)
    if (error) return

    try {
      await updateTeam.mutateAsync({ name: name.trim() })
      push(ru.teams.saved, 'success')
    } catch (caught) {
      setNameError(fieldErrors(caught).name)
      push(errorMessage(caught), 'error')
    }
  }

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

  async function handleRegenerate() {
    try {
      await regenerateCode.mutateAsync()
      setIsRegenerateOpen(false)
      push(ru.teams.codeRegenerated, 'success')
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleDelete() {
    try {
      await deleteTeam.mutateAsync(teamId)
      push(ru.teams.deleted, 'success')
      navigate('/teams', { replace: true })
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleAddMember(userId: string) {
    await addMember.mutateAsync({ userId })
    push(ru.teams.memberAdded, 'success')
  }

  async function handleRemoveMember() {
    if (!memberToRemove) return
    try {
      await removeMember.mutateAsync(memberToRemove.userId)
      push(ru.teams.memberRemoved, 'success')
      setMemberToRemove(null)
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleTransfer(newOwnerUserId: string) {
    await transferOwnership.mutateAsync({ newOwnerUserId })
    push(ru.teams.ownershipTransferred, 'success')
  }

  if (teamQuery.isLoading) {
    return <LoadingState label={ru.common.loading} />
  }

  if (teamQuery.isError) {
    const status = toApiError(teamQuery.error).status
    if (status === 404 || status === 403) {
      return <ErrorState message={errorMessage(teamQuery.error)} />
    }
    return <ErrorState message={ru.misc.pageError} onRetry={() => void teamQuery.refetch()} />
  }

  if (!team) {
    return <ErrorState message={ru.misc.pageError} onRetry={() => void teamQuery.refetch()} />
  }

  if (!canManage) {
    return (
      <div className="rounded-2xl border border-line bg-canvas/60 px-6 py-12 text-center">
        <h2 className="text-lg font-semibold text-ink-900">{ru.auth.insufficientRights}</h2>
        <p className="mt-2 text-sm text-ink-600">{ru.teams.settingsOwnerOnly}</p>
      </div>
    )
  }

  const members = membersQuery.data?.items ?? []
  const transferOptions = transferOptionsQuery.data?.items ?? []
  const canManageMembersNow = canManageMembers(team, user)

  return (
    <div className="space-y-6">
      <h2 className="text-2xl font-semibold text-ink-900">{ru.teams.settings}</h2>

      <Card className="space-y-4">
        <h3 className="text-lg font-medium text-ink-900">{ru.teams.rename}</h3>
        <form id={RENAME_FORM_ID} className="flex flex-wrap items-start gap-3" onSubmit={handleRename} noValidate>
          <div className="min-w-56 flex-1">
            <TextField
              label={ru.teams.name}
              value={name}
              error={nameError}
              maxLength={TEAM_NAME_MAX}
              onChange={(event) => setName(event.target.value)}
            />
          </div>
          <Button type="submit" className="mt-7" isLoading={updateTeam.isPending}>
            {ru.common.save}
          </Button>
        </form>
      </Card>

      <Card className="space-y-4">
        <div>
          <h3 className="text-lg font-medium text-ink-900">{ru.teams.inviteCode}</h3>
          <p className="mt-1 text-xs text-ink-600">{ru.teams.inviteCodeHint}</p>
        </div>
        {team.inviteCode ? (
          <div className="flex flex-wrap items-center gap-2">
            <code className="rounded-xl border border-line bg-canvas px-4 py-2 font-mono text-lg tracking-widest text-ink-900">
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
            <Button
              variant="secondary"
              isLoading={regenerateCode.isPending}
              onClick={() => setIsRegenerateOpen(true)}
            >
              <RefreshCw className="h-4 w-4" aria-hidden="true" />
              {ru.teams.regenerateCode}
            </Button>
          </div>
        ) : (
          <p className="text-sm text-ink-600">{ru.teams.inviteCodeUnavailable}</p>
        )}
      </Card>

      <Card>
        {membersQuery.isLoading ? (
          <LoadingState label={ru.common.loading} />
        ) : membersQuery.isError ? (
          <ErrorState message={ru.misc.pageError} onRetry={() => void membersQuery.refetch()} />
        ) : (
          <MemberList
            members={members}
            canManage={canManageMembersNow}
            currentUser={user}
            team={team}
            onAdd={() => setIsAddOpen(true)}
            onRemove={(member) => setMemberToRemove(member)}
            onTransfer={(member) => setTransferTarget(member)}
            page={membersPage}
            pageSize={MEMBERS_PAGE_SIZE}
            totalCount={membersQuery.data?.totalCount ?? 0}
            onPageChange={setMembersPage}
          />
        )}
      </Card>

      <Card className="flex flex-wrap items-center justify-between gap-4 border-danger/30">
        <div>
          <h3 className="text-lg font-medium text-ink-900">{ru.teams.deleteTeam}</h3>
          <p className="mt-1 text-xs text-ink-600">{ru.teams.deleteConfirm}</p>
        </div>
        <Button variant="danger" onClick={() => setIsDeleteOpen(true)}>
          <Trash2 className="h-4 w-4" aria-hidden="true" />
          {ru.teams.deleteTeam}
        </Button>
      </Card>

      <MemberAddDialog
        open={isAddOpen}
        onClose={() => setIsAddOpen(false)}
        onSubmit={handleAddMember}
      />

      <TransferOwnershipDialog
        open={transferTarget !== null}
        members={transferOptions.filter((member) => member.role === 'Member')}
        initialUserId={transferTarget?.userId ?? ''}
        onClose={() => setTransferTarget(null)}
        onSubmit={handleTransfer}
      />

      <ConfirmDialog
        open={memberToRemove !== null}
        title={ru.teams.remove}
        description={ru.teams.removeConfirm}
        confirmLabel={ru.common.delete}
        isConfirming={removeMember.isPending}
        onConfirm={() => void handleRemoveMember()}
        onClose={() => setMemberToRemove(null)}
      />

      <ConfirmDialog
        open={isRegenerateOpen}
        title={ru.teams.regenerateCode}
        description={ru.teams.regenerateCodeConfirm}
        isConfirming={regenerateCode.isPending}
        onConfirm={() => void handleRegenerate()}
        onClose={() => setIsRegenerateOpen(false)}
      />

      <ConfirmDialog
        open={isDeleteOpen}
        title={ru.teams.deleteTeam}
        description={ru.teams.deleteConfirm}
        confirmLabel={ru.common.delete}
        isConfirming={deleteTeam.isPending}
        onConfirm={() => void handleDelete()}
        onClose={() => setIsDeleteOpen(false)}
      />
    </div>
  )
}
