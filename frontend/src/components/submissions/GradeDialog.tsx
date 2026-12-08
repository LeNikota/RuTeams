import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { TextArea } from '@/components/ui/TextArea'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'
import { COMMENT_MAX, GRADE_MAX, GRADE_MIN, validateGrade, validateMaxLength } from '@/domain/validation'

export interface GradeValues {
  grade: number
  comment: string | null
}

export interface GradeDialogProps {
  open: boolean
  studentName: string
  onSubmit: (values: GradeValues) => Promise<void>
  onClose: () => void
}

const FORM_ID = 'grade-submission-form'
const GRADES = Array.from({ length: GRADE_MAX - GRADE_MIN + 1 }, (_, index) => GRADE_MIN + index)

export function GradeDialog({ open, studentName, onSubmit, onClose }: GradeDialogProps) {
  const [grade, setGrade] = useState(GRADE_MIN)
  const [comment, setComment] = useState('')
  const [gradeError, setGradeError] = useState<string | undefined>()
  const [commentError, setCommentError] = useState<string | undefined>()
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  useEffect(() => {
    if (!open) return
    setGrade(GRADE_MIN)
    setComment('')
    setGradeError(undefined)
    setCommentError(undefined)
    setBanner(null)
  }, [open])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    const nextGradeError = validateGrade(grade)
    const nextCommentError = validateMaxLength(comment, COMMENT_MAX, ru.submissions.gradeComment)
    setGradeError(nextGradeError ?? undefined)
    setCommentError(nextCommentError ?? undefined)
    if (nextGradeError || nextCommentError) return

    setIsPending(true)
    try {
      await onSubmit({ grade, comment: comment.trim() ? comment.trim() : null })
      onClose()
    } catch (caught) {
      const errors = fieldErrors(caught)
      setGradeError(errors.grade)
      setCommentError(errors.comment)
      setBanner(errorMessage(caught))
    } finally {
      setIsPending(false)
    }
  }

  return (
    <Modal
      open={open}
      title={ru.submissions.gradeDialogTitle}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={isPending}>
            {ru.common.cancel}
          </Button>
          <Button type="submit" form={FORM_ID} isLoading={isPending}>
            {ru.submissions.gradeAction}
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

        <fieldset>
          <legend className="mb-1.5 block text-sm font-medium text-ink-900">
            {ru.submissions.gradeField}
          </legend>
          <div className="flex flex-wrap gap-2">
            {GRADES.map((value) => (
              <button
                key={value}
                type="button"
                aria-pressed={grade === value}
                onClick={() => setGrade(value)}
                className={`h-10 w-10 rounded-xl border text-sm font-medium transition ${
                  grade === value
                    ? 'border-primary-600 bg-primary-600 text-white'
                    : 'border-line bg-surface text-ink-900 hover:bg-canvas'
                }`}
              >
                {value}
              </button>
            ))}
          </div>
          {gradeError ? <p className="mt-1.5 text-xs text-danger">{gradeError}</p> : null}
        </fieldset>

        <div>
          <TextArea
            label={ru.submissions.gradeComment}
            value={comment}
            error={commentError}
            maxLength={COMMENT_MAX}
            rows={4}
            placeholder={ru.submissions.gradeCommentPlaceholder}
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