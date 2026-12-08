import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { FilePicker } from '@/components/files/FilePicker'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { TextArea } from '@/components/ui/TextArea'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'
import { COMMENT_MAX, validateMaxLength } from '@/domain/validation'
import type { FileDto } from '@/types/file'

export interface SubmitWorkValues {
  comment: string
  fileIds: string[]
}

export interface SubmitWorkDialogProps {
  open: boolean
  mode: 'submit' | 'resubmit'
  onUpload: (file: File) => Promise<FileDto>
  onSubmit: (values: SubmitWorkValues) => Promise<void>
  onClose: () => void
}

const FORM_ID = 'submit-work-form'

export function SubmitWorkDialog({
  open,
  mode,
  onUpload,
  onSubmit,
  onClose,
}: SubmitWorkDialogProps) {
  const [comment, setComment] = useState('')
  const [files, setFiles] = useState<FileDto[]>([])
  const [commentError, setCommentError] = useState<string | undefined>()
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  useEffect(() => {
    if (!open) return
    setComment('')
    setFiles([])
    setCommentError(undefined)
    setBanner(null)
  }, [open])

  async function handleUpload(file: File): Promise<FileDto> {
    const uploaded = await onUpload(file)
    setFiles((current) => [...current, uploaded])
    return uploaded
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    const nextCommentError = validateMaxLength(comment, COMMENT_MAX, ru.submissions.comment)
    setCommentError(nextCommentError ?? undefined)
    if (nextCommentError) return

    setIsPending(true)
    try {
      await onSubmit({ comment: comment.trim(), fileIds: files.map((file) => file.id) })
      onClose()
    } catch (caught) {
      const errors = fieldErrors(caught)
      setCommentError(errors.comment)
      setBanner(errorMessage(caught))
    } finally {
      setIsPending(false)
    }
  }

  return (
    <Modal
      open={open}
      title={mode === 'submit' ? ru.submissions.submitTitle : ru.submissions.resubmitTitle}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={isPending}>
            {ru.common.cancel}
          </Button>
          <Button type="submit" form={FORM_ID} isLoading={isPending}>
            {mode === 'submit' ? ru.submissions.submit : ru.submissions.resubmit}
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
        <div>
          <TextArea
            label={ru.submissions.comment}
            value={comment}
            error={commentError}
            maxLength={COMMENT_MAX}
            rows={4}
            placeholder={ru.submissions.commentPlaceholder}
            onChange={(event) => setComment(event.target.value)}
          />
          <p className="mt-1 text-right text-xs text-ink-600">
            {comment.length} / {COMMENT_MAX}
          </p>
        </div>
        <div>
          <p className="mb-2 text-sm font-medium text-ink-900">{ru.common.attachments}</p>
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