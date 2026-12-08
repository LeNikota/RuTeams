import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { Tabs } from '@/components/ui/Tabs'
import { TextField } from '@/components/ui/TextField'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'
import {
  INVITE_CODE_LENGTH,
  TEAM_NAME_MAX,
  validateInviteCode,
  validateMaxLength,
  validateRequired,
} from '@/domain/validation'

type TeamAccessMode = 'create' | 'join'

const TAB_ITEMS = [
  { value: 'create', label: ru.teams.createTab },
  { value: 'join', label: ru.teams.joinTab },
]

const FORM_ID = 'team-access-form'

export interface TeamAccessDialogProps {
  open: boolean
  onClose: () => void
  onCreate: (name: string) => Promise<void>
  onJoin: (code: string) => Promise<void>
}

export function TeamAccessDialog({ open, onClose, onCreate, onJoin }: TeamAccessDialogProps) {
  const [mode, setMode] = useState<TeamAccessMode>('create')
  const [name, setName] = useState('')
  const [code, setCode] = useState('')
  const [nameError, setNameError] = useState<string | undefined>()
  const [codeError, setCodeError] = useState<string | undefined>()
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  useEffect(() => {
    if (!open) return
    setMode('create')
    setName('')
    setCode('')
    setNameError(undefined)
    setCodeError(undefined)
    setBanner(null)
  }, [open])

  function handleModeChange(value: string) {
    setMode(value === 'join' ? 'join' : 'create')
    setNameError(undefined)
    setCodeError(undefined)
    setBanner(null)
  }

  async function handleCreate() {
    const error =
      validateRequired(name, ru.teams.name) ?? validateMaxLength(name, TEAM_NAME_MAX, ru.teams.name)
    setNameError(error ?? undefined)
    if (error) return

    setIsPending(true)
    try {
      await onCreate(name.trim())
      onClose()
    } catch (caught) {
      setNameError(fieldErrors(caught).name)
      setBanner(errorMessage(caught))
    } finally {
      setIsPending(false)
    }
  }

  async function handleJoin() {
    const error = validateInviteCode(code)
    setCodeError(error ?? undefined)
    if (error) return

    setIsPending(true)
    try {
      await onJoin(code.trim())
      onClose()
    } catch (caught) {
      setCodeError(fieldErrors(caught).inviteCode)
      setBanner(errorMessage(caught))
    } finally {
      setIsPending(false)
    }
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)
    if (mode === 'create') {
      void handleCreate()
    } else {
      void handleJoin()
    }
  }

  return (
    <Modal
      open={open}
      title={ru.teams.accessButton}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={isPending}>
            {ru.common.cancel}
          </Button>
          <Button type="submit" form={FORM_ID} isLoading={isPending}>
            {mode === 'create' ? ru.teams.create : ru.teams.join}
          </Button>
        </>
      }
    >
      <Tabs items={TAB_ITEMS} value={mode} onChange={handleModeChange} />

      {banner ? (
        <div
          role="alert"
          className="mt-4 rounded-xl border border-danger/30 bg-danger/5 px-4 py-3 text-sm text-danger"
        >
          {banner}
        </div>
      ) : null}

      <form id={FORM_ID} className="mt-4 space-y-4" onSubmit={handleSubmit} noValidate>
        {mode === 'create' ? (
          <TextField
            label={ru.teams.name}
            value={name}
            error={nameError}
            maxLength={TEAM_NAME_MAX}
            autoFocus
            onChange={(event) => setName(event.target.value)}
          />
        ) : (
          <TextField
            label={ru.teams.inviteCode}
            value={code}
            error={codeError}
            hint={ru.teams.inviteCodePlaceholder}
            maxLength={INVITE_CODE_LENGTH}
            autoComplete="off"
            autoCapitalize="characters"
            autoFocus
            onChange={(event) => setCode(event.target.value.toUpperCase())}
          />
        )}
      </form>
    </Modal>
  )
}