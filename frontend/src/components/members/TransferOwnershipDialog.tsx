import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { SelectField } from '@/components/ui/SelectField'
import { errorMessage } from '@/domain/errors'
import { ru } from '@/domain/labels'
import type { TeamMemberDto } from '@/types/team'

const FORM_ID = 'transfer-ownership-form'

export interface TransferOwnershipDialogProps {
  open: boolean
  members: TeamMemberDto[]
  initialUserId?: string
  onClose: () => void
  onSubmit: (userId: string) => Promise<void>
}

export function TransferOwnershipDialog({
  open,
  members,
  initialUserId = '',
  onClose,
  onSubmit,
}: TransferOwnershipDialogProps) {
  const [selectedUserId, setSelectedUserId] = useState(initialUserId)
  const [error, setError] = useState<string | undefined>()
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  useEffect(() => {
    if (!open) return
    setSelectedUserId(initialUserId)
    setError(undefined)
    setBanner(null)
  }, [open, initialUserId])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    if (!selectedUserId) {
      setError(ru.teams.newOwnerRequired)
      return
    }
    setError(undefined)

    setIsPending(true)
    try {
      await onSubmit(selectedUserId)
      onClose()
    } catch (caught) {
      setBanner(errorMessage(caught))
    } finally {
      setIsPending(false)
    }
  }

  return (
    <Modal
      open={open}
      title={ru.teams.transferOwnership}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={isPending}>
            {ru.common.cancel}
          </Button>
          <Button type="submit" form={FORM_ID} isLoading={isPending}>
            {ru.common.confirm}
          </Button>
        </>
      }
    >
      <form id={FORM_ID} className="space-y-4" onSubmit={handleSubmit} noValidate>
        {banner ? (
          <div
            role="alert"
            className="rounded-xl border border-danger/30 bg-danger/5 px-4 py-3 text-sm text-danger"
          >
            {banner}
          </div>
        ) : null}
        <p className="text-sm text-ink-600">{ru.teams.transferOwnershipConfirm}</p>
        <SelectField
          label={ru.teams.newOwner}
          value={selectedUserId}
          error={error}
          onChange={(event) => setSelectedUserId(event.target.value)}
        >
          <option value="">{ru.teams.newOwnerPlaceholder}</option>
          {members.map((member) => (
            <option key={member.userId} value={member.userId}>
              {member.displayName} · {member.email}
            </option>
          ))}
        </SelectField>
      </form>
    </Modal>
  )
}
