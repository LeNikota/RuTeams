import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { TextField } from '@/components/ui/TextField'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'
import { CHANNEL_NAME_MAX, validateMaxLength, validateRequired } from '@/domain/validation'

const FORM_ID = 'channel-form'

export interface ChannelFormDialogProps {
  open: boolean
  mode: 'create' | 'edit'
  initialName?: string
  onSubmit: (name: string) => Promise<void>
  onClose: () => void
}

export function ChannelFormDialog({
  open,
  mode,
  initialName = '',
  onSubmit,
  onClose,
}: ChannelFormDialogProps) {
  const [name, setName] = useState(initialName)
  const [nameError, setNameError] = useState<string | undefined>()
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  useEffect(() => {
    if (!open) return
    setName(initialName)
    setNameError(undefined)
    setBanner(null)
  }, [open, initialName])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    const error =
      validateRequired(name, ru.channels.name) ??
      validateMaxLength(name, CHANNEL_NAME_MAX, ru.channels.name)
    setNameError(error ?? undefined)
    if (error) return

    setIsPending(true)
    try {
      await onSubmit(name.trim())
      onClose()
    } catch (caught) {
      setNameError(fieldErrors(caught).name)
      setBanner(errorMessage(caught))
    } finally {
      setIsPending(false)
    }
  }

  return (
    <Modal
      open={open}
      title={mode === 'create' ? ru.channels.createTitle : ru.channels.renameTitle}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={isPending}>
            {ru.common.cancel}
          </Button>
          <Button type="submit" form={FORM_ID} isLoading={isPending}>
            {mode === 'create' ? ru.common.create : ru.common.save}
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
          label={ru.channels.name}
          value={name}
          error={nameError}
          maxLength={CHANNEL_NAME_MAX}
          autoFocus
          onChange={(event) => setName(event.target.value)}
        />
      </form>
    </Modal>
  )
}
