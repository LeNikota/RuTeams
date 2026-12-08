import { Avatar } from '@/components/ui/Avatar'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { Pagination } from '@/components/ui/Pagination'
import { SelectField } from '@/components/ui/SelectField'
import { formatDateTime } from '@/domain/format'
import { ru, statusTone, submissionStatusLabel } from '@/domain/labels'
import type { SubmissionStatus } from '@/types/api'
import type { SubmissionDto } from '@/types/submission'

export interface SubmissionsTableProps {
  submissions: SubmissionDto[]
  status: SubmissionStatus | undefined
  onStatusChange: (status: SubmissionStatus | undefined) => void
  page: number
  pageSize: number
  totalCount: number
  onPageChange: (page: number) => void
  canGrade: boolean
  currentUserId: string | null
  isAdmin: boolean
  onGrade: (submission: SubmissionDto) => void
  onReturn: (submission: SubmissionDto) => void
}

const FILTER_OPTIONS: { value: SubmissionStatus | 'all'; label: string }[] = [
  { value: 'all', label: ru.submissions.filterAll },
  { value: 'OnReview', label: ru.submissions.filterOnReview },
  { value: 'NeedsRevision', label: ru.submissions.filterNeedsRevision },
  { value: 'Completed', label: ru.submissions.filterCompleted },
]

export function SubmissionsTable({
  submissions,
  status,
  onStatusChange,
  page,
  pageSize,
  totalCount,
  onPageChange,
  canGrade,
  currentUserId,
  isAdmin,
  onGrade,
  onReturn,
}: SubmissionsTableProps) {
  function handleFilterChange(value: string) {
    onStatusChange(value === 'all' ? undefined : (value as SubmissionStatus))
  }

  return (
    <section className="rounded-2xl border border-line bg-surface p-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-lg font-medium text-ink-900">{ru.submissions.tableTitle}</h2>
        <div className="w-full max-w-56">
          <SelectField
            label={ru.submissions.filterLabel}
            value={status ?? 'all'}
            onChange={(event) => handleFilterChange(event.target.value)}
          >
            {FILTER_OPTIONS.map((option) => (
              <option key={option.value} value={option.value}>
                {option.label}
              </option>
            ))}
          </SelectField>
        </div>
      </div>

      {submissions.length === 0 ? (
        <div className="mt-5">
          <EmptyState title={ru.submissions.empty} />
        </div>
      ) : (
        <div className="mt-5 overflow-x-auto rounded-2xl border border-line">
          <table className="w-full text-left text-sm">
            <thead className="bg-canvas text-xs uppercase tracking-wide text-ink-600">
              <tr>
                <th className="px-4 py-3 font-medium">{ru.submissions.student}</th>
                <th className="px-4 py-3 font-medium">{ru.submissions.submitted}</th>
                <th className="px-4 py-3 font-medium">{ru.submissions.late}</th>
                <th className="px-4 py-3 font-medium">{ru.submissions.grade}</th>
                <th className="px-4 py-3 text-right font-medium">{ru.common.actions}</th>
              </tr>
            </thead>
            <tbody>
              {submissions.map((submission) => {
                const isOwnSubmission = submission.student.id === currentUserId
                const showActions = canGrade && submission.status === 'OnReview'
                const canGradeRow = !isOwnSubmission || isAdmin
                return (
                  <tr key={submission.student.id} className="border-t border-line">
                    <td className="px-4 py-3">
                      <div className="flex items-center gap-2.5">
                        <Avatar name={submission.student.displayName} size="sm" />
                        <div className="min-w-0">
                          <p className="truncate font-medium text-ink-900">
                            {submission.student.displayName}
                          </p>
                          <p className="truncate text-xs text-ink-600">{submission.student.email}</p>
                        </div>
                      </div>
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-ink-600">
                      {formatDateTime(submission.submittedAtUtc)}
                      <span className="ml-2">
                        <Badge tone={statusTone(submission.status)}>
                          {submissionStatusLabel(submission.status)}
                        </Badge>
                      </span>
                    </td>
                    <td className="px-4 py-3">
                      {submission.isLate ? (
                        <Badge tone="warning">{ru.submissions.late}</Badge>
                      ) : (
                        <span className="text-ink-600">—</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-ink-900">
                      {submission.grade !== null ? submission.grade : '—'}
                    </td>
                    <td className="px-4 py-3">
                      {showActions ? (
                        <div className="flex flex-wrap justify-end gap-2">
                          {canGradeRow ? (
                            <Button size="sm" onClick={() => onGrade(submission)}>
                              {ru.submissions.gradeAction}
                            </Button>
                          ) : null}
                          <Button variant="secondary" size="sm" onClick={() => onReturn(submission)}>
                            {ru.submissions.returnAction}
                          </Button>
                        </div>
                      ) : (
                        <span className="block text-right text-ink-600">—</span>
                      )}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}

      {totalCount > 0 ? (
        <div className="mt-5">
          <Pagination page={page} pageSize={pageSize} totalCount={totalCount} onChange={onPageChange} />
        </div>
      ) : null}
    </section>
  )
}