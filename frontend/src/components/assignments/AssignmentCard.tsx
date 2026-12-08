import { CalendarClock, ClipboardList, Pencil, Trash2, Users } from 'lucide-react'
import { Badge } from '@/components/ui/Badge'
import { IconButton } from '@/components/ui/IconButton'
import { formatDateTime } from '@/domain/format'
import { ru, statusTone, submissionStatusLabel } from '@/domain/labels'
import type { AssignmentDto } from '@/types/assignment'

export interface AssignmentCardProps {
  assignment: AssignmentDto
  canManage: boolean
  onOpen: (assignment: AssignmentDto) => void
  onEdit: (assignment: AssignmentDto) => void
  onDelete: (assignment: AssignmentDto) => void
}

export function AssignmentCard({ assignment, canManage, onOpen, onEdit, onDelete }: AssignmentCardProps) {
  return (
    <article className="rounded-2xl border border-line bg-surface p-5 transition hover:border-primary-600/40 hover:shadow-lg">
      <div className="flex items-start justify-between gap-3">
        <button
          type="button"
          onClick={() => onOpen(assignment)}
          className="group min-w-0 flex-1 text-left focus:outline-none focus-visible:ring-2 focus-visible:ring-primary-50"
        >
          <span className="flex items-center gap-2 text-xs text-ink-600">
            <ClipboardList className="h-3.5 w-3.5" aria-hidden="true" />
            <span className="truncate">{assignment.author.displayName}</span>
          </span>
          <span className="mt-3 block truncate text-lg font-medium text-ink-900 transition group-hover:text-primary-700">
            {assignment.title}
          </span>
          <span className="mt-2 line-clamp-2 block whitespace-pre-line text-sm text-ink-600">
            {assignment.description}
          </span>
        </button>

        {canManage ? (
          <div className="flex shrink-0 items-center gap-1">
            <IconButton label={ru.assignments.edit} size="sm" onClick={() => onEdit(assignment)}>
              <Pencil className="h-4 w-4" aria-hidden="true" />
            </IconButton>
            <IconButton
              label={ru.assignments.delete}
              size="sm"
              className="text-danger hover:bg-danger/10 hover:text-danger"
              onClick={() => onDelete(assignment)}
            >
              <Trash2 className="h-4 w-4" aria-hidden="true" />
            </IconButton>
          </div>
        ) : null}
      </div>

      <div className="mt-4 flex flex-wrap items-center justify-between gap-2">
        <div className="flex flex-wrap items-center gap-3 text-xs text-ink-600">
          <span className="inline-flex items-center gap-1.5">
            <CalendarClock className="h-3.5 w-3.5" aria-hidden="true" />
            {assignment.deadlineUtc ? formatDateTime(assignment.deadlineUtc) : ru.assignments.noDeadline}
          </span>
          <span className="inline-flex items-center gap-1.5">
            <Users className="h-3.5 w-3.5" aria-hidden="true" />
            {assignment.submissionCount} {ru.assignments.submittedCount}
          </span>
        </div>
        <Badge tone={statusTone(assignment.myStatus)}>{submissionStatusLabel(assignment.myStatus)}</Badge>
      </div>
    </article>
  )
}