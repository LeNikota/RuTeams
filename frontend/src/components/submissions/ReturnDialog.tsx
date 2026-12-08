import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { TextArea } from '@/components/ui/TextArea'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'
import { COMMENT_MAX, validateMaxLength, validateRequired } from '@/domain/validation'

export interface ReturnValues {
  comment: string
}

export interface ReturnDialogProps {
  open: boolean
  studentName: string
  onSubmit: (values: ReturnValues) => Promise<void>
  onClose: () => void
}

const FORM_ID = 'return-submission-form'

export function ReturnDialog({ open, studentName, onSubmit, onClose }: ReturnDialogProps) {
  const [comment, setComment] = useState('')
  const [commentError, setCommentError] = useState<string | undefined>()
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  useEffect(() => {
    if (!open) return
    setComment('')
    setCommentError(undefined)
    setBanner(null)
  }, [open])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    const nextCommentError =
      validateRequired(comment, ru.submissions.comment) ??
      validateMaxLength(comment, COMMENT_MAX, ru.submissions.comment)
    setCommentError(nextCommentError ?? undefined)
    if (nextCommentError) return

    setIsPending(true)
    try {
      await onSubmit({ comment: comment.trim() })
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
      title={ru.submissions.returnDialogTitle}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={isPending}>
            {ru.common.cancel}
          </Button>
          <Button type="submit" form={FORM_ID} isLoading={isPending}>
            {ru.submissions.returnAction}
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

        <p className="text-sm text-ink-600">{studentName}</p>

        <div>
          <TextArea
            label={ru.submissions.comment}
            value={comment}
            error={commentError}
            maxLength={COMMENT_MAX}
            rows={4}
            placeholder={ru.submissions.returnCommentPlaceholder}
            onChange={(event) => setComment(event.target.value)}
          />
          <p className="mt-1 text-right text-xs text-ink-600">
            {comment.length} / {COMMENT_MAX}
          </p>
        </div>
      </form>
    </Modal>
  )
}