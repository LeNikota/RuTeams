import { useEffect, useState } from 'react'
import { CheckCircle2, RotateCcw, Send } from 'lucide-react'
import { AttachmentList } from '@/components/files/AttachmentList'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { formatDateTime } from '@/domain/format'
import { ru, statusTone, submissionStatusLabel } from '@/domain/labels'
import type { FileDto } from '@/types/file'
import type { SubmissionDto } from '@/types/submission'

export interface SubmissionStatusPanelProps {
  submission: SubmissionDto
  canSubmit: boolean
  isWithdrawing?: boolean
  onOpenSubmit: () => void
  onWithdraw: () => void
  onDownload: (file: FileDto) => void
  isDownloading?: boolean
}

export function SubmissionStatusPanel({
  submission,
  canSubmit,
  isWithdrawing = false,
  onOpenSubmit,
  onWithdraw,
  onDownload,
  isDownloading = false,
}: SubmissionStatusPanelProps) {
  const [isConfirmOpen, setIsConfirmOpen] = useState(false)
  const isNotStarted = submission.status === 'NotStarted'
  const canResubmit = submission.status === 'NeedsRevision' || submission.status === 'Completed'
  const canWithdraw = submission.status === 'OnReview'

  useEffect(() => {
    if (!canWithdraw) setIsConfirmOpen(false)
  }, [canWithdraw])

  return (
    <section className="rounded-2xl border border-line bg-surface p-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-2">
          <h2 className="text-lg font-medium text-ink-900">{ru.submissions.myWork}</h2>
          <Badge tone={statusTone(submission.status)}>{submissionStatusLabel(submission.status)}</Badge>
          {submission.isLate ? <Badge tone="warning">{ru.submissions.late}</Badge> : null}
        </div>

        {canSubmit ? (
          <div className="flex items-center gap-2">
            {isNotStarted || canResubmit ? (
              <Button size="sm" onClick={onOpenSubmit}>
                <Send className="h-4 w-4" aria-hidden="true" />
                {isNotStarted ? ru.submissions.submit : ru.submissions.resubmit}
              </Button>
            ) : null}
            {canWithdraw ? (
              <Button
                variant="secondary"
                size="sm"
                isLoading={isWithdrawing}
                onClick={() => setIsConfirmOpen(true)}
              >
                <RotateCcw className="h-4 w-4" aria-hidden="true" />
                {ru.submissions.withdraw}
              </Button>
            ) : null}
          </div>
        ) : null}
      </div>

      {isNotStarted ? (
        <p className="mt-3 text-sm text-ink-600">{ru.submissions.notSubmitted}</p>
      ) : (
        <div className="mt-4 space-y-4">
          <p className="text-xs text-ink-600">
            {ru.submissions.submittedAt}: {formatDateTime(submission.submittedAtUtc)}
          </p>

          {submission.comment ? (
            <div>
              <p className="text-xs font-medium uppercase tracking-wide text-ink-600">
                {ru.submissions.comment}
              </p>
              <p className="mt-1 whitespace-pre-line break-words text-sm text-ink-900">
                {submission.comment}
              </p>
            </div>
          ) : null}

          <AttachmentList
            files={submission.files}
            onDownload={onDownload}
            isDownloading={isDownloading}
          />

          {submission.grade !== null ? (
            <div className="flex items-center gap-2 rounded-xl bg-success/5 px-4 py-3">
              <CheckCircle2 className="h-4 w-4 text-success" aria-hidden="true" />
              <p className="text-sm font-medium text-ink-900">
                {ru.submissions.grade}: {submission.grade}
              </p>
            </div>
          ) : null}

          {submission.reviewComment ? (
            <div>
              <p className="text-xs font-medium uppercase tracking-wide text-ink-600">
                {ru.submissions.reviewComment}
              </p>
              <p className="mt-1 whitespace-pre-line break-words text-sm text-ink-900">
                {submission.reviewComment}
              </p>
            </div>
          ) : null}
        </div>
      )}

      <ConfirmDialog
        open={isConfirmOpen}
        title={ru.submissions.withdraw}
        description={ru.submissions.withdrawConfirm}
        confirmLabel={ru.submissions.withdraw}
        isConfirming={isWithdrawing}
        onConfirm={() => {
          setIsConfirmOpen(false)
          onWithdraw()
        }}
        onClose={() => setIsConfirmOpen(false)}
      />
    </section>
  )
}