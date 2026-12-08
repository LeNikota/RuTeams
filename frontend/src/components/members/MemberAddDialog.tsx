import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { TextField } from '@/components/ui/TextField'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'

const GUID_PATTERN = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const FORM_ID = 'member-add-form'

export interface MemberAddDialogProps {
  open: boolean
  onClose: () => void
  onSubmit: (userId: string) => Promise<void>
}

export function MemberAddDialog({ open, onClose, onSubmit }: MemberAddDialogProps) {
  const [userId, setUserId] = useState('')
  const [userIdError, setUserIdError] = useState<string | undefined>()
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  useEffect(() => {
    if (!open) return
    setUserId('')
    setUserIdError(undefined)
    setBanner(null)
  }, [open])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    const trimmed = userId.trim()
    if (!GUID_PATTERN.test(trimmed)) {
      setUserIdError(ru.teams.userIdInvalid)
      return
    }
    setUserIdError(undefined)

    setIsPending(true)
    try {
      await onSubmit(trimmed)
      onClose()
    } catch (caught) {
      setUserIdError(fieldErrors(caught).userId)
      setBanner(errorMessage(caught))
    } finally {
      setIsPending(false)
    }
  }

  return (
    <Modal
      open={open}
      title={ru.teams.addById}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={isPending}>
            {ru.common.cancel}
          </Button>
          <Button type="submit" form={FORM_ID} isLoading={isPending}>
            {ru.common.add}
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
        <TextField
          label={ru.teams.userId}
          value={userId}
          error={userIdError}
          hint={ru.teams.addByIdHint}
          autoFocus
          autoComplete="off"
          onChange={(event) => setUserId(event.target.value)}
        />
      </form>
    </Modal>
  )
}
