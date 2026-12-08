import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { FilePicker } from '@/components/files/FilePicker'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { TextArea } from '@/components/ui/TextArea'
import { TextField } from '@/components/ui/TextField'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { fromDatetimeLocal, toDatetimeLocal } from '@/domain/format'
import { ru } from '@/domain/labels'
import {
  ASSIGNMENT_DESCRIPTION_MAX,
  ASSIGNMENT_TITLE_MAX,
  validateMaxLength,
  validateRequired,
} from '@/domain/validation'
import type { AssignmentDto } from '@/types/assignment'
import type { FileDto } from '@/types/file'

export interface AssignmentEditorValues {
  title: string
  description: string
  deadlineUtc: string | null
  fileIds: string[]
}

export interface AssignmentEditorDialogProps {
  open: boolean
  mode: 'create' | 'edit'
  initial?: AssignmentDto
  onUpload: (file: File) => Promise<FileDto>
  onSubmit: (values: AssignmentEditorValues) => Promise<void>
  onClose: () => void
}

const FORM_ID = 'assignment-editor-form'

export function AssignmentEditorDialog({
  open,
  mode,
  initial,
  onUpload,
  onSubmit,
  onClose,
}: AssignmentEditorDialogProps) {
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [deadline, setDeadline] = useState('')
  const [files, setFiles] = useState<FileDto[]>([])
  const [titleError, setTitleError] = useState<string | undefined>()
  const [descriptionError, setDescriptionError] = useState<string | undefined>()
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  useEffect(() => {
    if (!open) return
    setTitle(initial?.title ?? '')
    setDescription(initial?.description ?? '')
    setDeadline(toDatetimeLocal(initial?.deadlineUtc ?? null))
    setFiles(initial?.files ?? [])
    setTitleError(undefined)
    setDescriptionError(undefined)
    setBanner(null)
  }, [open, initial])

  async function handleUpload(file: File): Promise<FileDto> {
    const uploaded = await onUpload(file)
    setFiles((current) => [...current, uploaded])
    return uploaded
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    const nextTitleError =
      validateRequired(title, ru.assignments.title) ??
      validateMaxLength(title, ASSIGNMENT_TITLE_MAX, ru.assignments.title)
    const nextDescriptionError =
      validateRequired(description, ru.assignments.description) ??
      validateMaxLength(description, ASSIGNMENT_DESCRIPTION_MAX, ru.assignments.description)
    setTitleError(nextTitleError ?? undefined)
    setDescriptionError(nextDescriptionError ?? undefined)
    if (nextTitleError || nextDescriptionError) return

    setIsPending(true)
    try {
      await onSubmit({
        title: title.trim(),
        description: description.trim(),
        deadlineUtc: fromDatetimeLocal(deadline),
        fileIds: files.map((file) => file.id),
      })
      onClose()
    } catch (caught) {
      const errors = fieldErrors(caught)
      setTitleError(errors.title)
      setDescriptionError(errors.description)
      setBanner(errorMessage(caught))
    } finally {
      setIsPending(false)
    }
  }

  return (
    <Modal
      open={open}
      title={mode === 'create' ? ru.assignments.newTitle : ru.assignments.editTitle}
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
          label={ru.assignments.title}
          value={title}
          error={titleError}
          maxLength={ASSIGNMENT_TITLE_MAX}
          placeholder={ru.assignments.titlePlaceholder}
          autoFocus
          onChange={(event) => setTitle(event.target.value)}
        />
        <div>
          <TextArea
            label={ru.assignments.description}
            value={description}
            error={descriptionError}
            maxLength={ASSIGNMENT_DESCRIPTION_MAX}
            rows={6}
            placeholder={ru.assignments.descriptionPlaceholder}
            onChange={(event) => setDescription(event.target.value)}
          />
          <p className="mt-1 text-right text-xs text-ink-600">
            {description.length} / {ASSIGNMENT_DESCRIPTION_MAX}
          </p>
        </div>
        <TextField
          label={ru.assignments.deadline}
          type="datetime-local"
          value={deadline}
          onChange={(event) => setDeadline(event.target.value)}
        />
        <div>
          <p className="mb-2 text-sm font-medium text-ink-900">{ru.assignments.attachments}</p>
          <FilePicker
            files={files}
            onUpload={handleUpload}
            onRemove={(fileId) => setFiles((current) => current.filter((file) => file.id !== fileId))}
            disabled={isPending}
          />
        </div>
      </form>
    </Modal>
  )
}