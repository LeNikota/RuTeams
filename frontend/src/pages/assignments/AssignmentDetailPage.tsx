import { useState } from 'react'
import { ArrowLeft, CalendarClock, Pencil, Trash2 } from 'lucide-react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { toApiError } from '@/api/errors'
import { useToast } from '@/components/feedback/ToastProvider'
import { AssignmentEditorDialog } from '@/components/assignments/AssignmentEditorDialog'
import { CommentComposer } from '@/components/comments/CommentComposer'
import { CommentItem } from '@/components/comments/CommentItem'
import { CommentList } from '@/components/comments/CommentList'
import { AttachmentList } from '@/components/files/AttachmentList'
import { SubmitWorkDialog } from '@/components/submissions/SubmitWorkDialog'
import { SubmissionStatusPanel } from '@/components/submissions/SubmissionStatusPanel'
import { Avatar } from '@/components/ui/Avatar'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { ErrorState } from '@/components/ui/ErrorState'
import { LoadingState } from '@/components/ui/LoadingState'
import { GradeDialog } from '@/components/submissions/GradeDialog'
import { ReturnDialog } from '@/components/submissions/ReturnDialog'
import { SubmissionsTable } from '@/components/submissions/SubmissionsTable'
import { useAssignmentQuery, useDeleteAssignment, useUpdateAssignment } from '@/hooks/useAssignments'
import {
  useAssignmentCommentsQuery,
  useCreateAssignmentComment,
  useDeleteComment,
  useUpdateComment,
} from '@/hooks/useComments'
import { useDownloadFile, useUploadFile } from '@/hooks/useFiles'
import {
  SUBMISSIONS_PAGE_SIZE,
  useGradeSubmission,
  useMySubmissionQuery,
  useReturnSubmission,
  useSubmitWork,
  useSubmissionsQuery,
  useWithdrawSubmission,
} from '@/hooks/useSubmissions'
import { errorMessage } from '@/domain/errors'
import { formatDateTime } from '@/domain/format'
import { ru } from '@/domain/labels'
import {
  canEditComment,
  canManageAssignments,
  canReviewSubmissions,
  isAdmin as isAdminUser,
} from '@/domain/permissions'
import { useTeamOutlet } from '@/pages/teams/TeamLayout'
import type { AssignmentEditorValues } from '@/components/assignments/AssignmentEditorDialog'
import type { SubmitWorkValues } from '@/components/submissions/SubmitWorkDialog'
import type { GradeValues } from '@/components/submissions/GradeDialog'
import type { ReturnValues } from '@/components/submissions/ReturnDialog'
import type { SubmissionStatus } from '@/types/api'
import type { FileDto } from '@/types/file'
import type { SubmissionDto } from '@/types/submission'

export function AssignmentDetailPage() {
  const { teamId = '', channelId = '', assignmentId = '' } = useParams()
  const { team, user } = useTeamOutlet()
  const navigate = useNavigate()
  const { push } = useToast()

  const assignmentQuery = useAssignmentQuery(assignmentId)
  const submissionQuery = useMySubmissionQuery(assignmentId)
  const commentsQuery = useAssignmentCommentsQuery(assignmentId)
  const updateAssignment = useUpdateAssignment(channelId)
  const deleteAssignment = useDeleteAssignment(channelId)
  const submitWork = useSubmitWork(assignmentId)
  const withdrawSubmission = useWithdrawSubmission(assignmentId)
  const uploadFile = useUploadFile()
  const downloadFile = useDownloadFile()
  const createComment = useCreateAssignmentComment(assignmentId)
  const updateComment = useUpdateComment()
  const deleteComment = useDeleteComment()

  const [isEditorOpen, setIsEditorOpen] = useState(false)
  const [isDeleteOpen, setIsDeleteOpen] = useState(false)
  const [isSubmitOpen, setIsSubmitOpen] = useState(false)
  const [editingCommentId, setEditingCommentId] = useState<string | null>(null)
  const [submissionsPage, setSubmissionsPage] = useState(1)
  const [submissionsStatus, setSubmissionsStatus] = useState<SubmissionStatus | undefined>(undefined)
  const [gradeTarget, setGradeTarget] = useState<SubmissionDto | null>(null)
  const [returnTarget, setReturnTarget] = useState<SubmissionDto | null>(null)

  const canReview = canReviewSubmissions(team, user)
  const submissionsQuery = useSubmissionsQuery(
    canReview ? assignmentId : '',
    submissionsPage,
    submissionsStatus,
  )
  const gradeSubmission = useGradeSubmission(assignmentId)
  const returnSubmission = useReturnSubmission(assignmentId)

  const assignment = assignmentQuery.data
  const submission = submissionQuery.data
  const comments = commentsQuery.data?.pages.flatMap((page) => page.items) ?? []
  const totalCount = commentsQuery.data?.pages[0]?.totalCount ?? 0
  const canManage = canManageAssignments(team, user)
  const isResubmit = submission ? submission.status !== 'NotStarted' : false

  async function handleUpdateAssignment(values: AssignmentEditorValues) {
    await updateAssignment.mutateAsync({ assignmentId, body: values })
    push(ru.assignments.updated, 'success')
  }

  async function handleDeleteAssignment() {
    try {
      await deleteAssignment.mutateAsync(assignmentId)
      push(ru.assignments.deleted, 'success')
      navigate(`/teams/${teamId}/channels/${channelId}?tab=assignments`, { replace: true })
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleSubmitWork(values: SubmitWorkValues) {
    await submitWork.mutateAsync(values)
    push(ru.submissions.workSubmitted, 'success')
  }

  async function handleWithdraw() {
    try {
      await withdrawSubmission.mutateAsync()
      push(ru.submissions.withdrawn, 'success')
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleGrade(values: GradeValues) {
    if (!gradeTarget) return
    try {
      await gradeSubmission.mutateAsync({ studentId: gradeTarget.student.id, body: values })
      push(ru.submissions.graded, 'success')
      setGradeTarget(null)
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleReturn(values: ReturnValues) {
    if (!returnTarget) return
    try {
      await returnSubmission.mutateAsync({ studentId: returnTarget.student.id, body: values })
      push(ru.submissions.returned, 'success')
      setReturnTarget(null)
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  function handleFilterChange(nextStatus: SubmissionStatus | undefined) {
    setSubmissionsStatus(nextStatus)
    setSubmissionsPage(1)
  }

  async function handleCreateComment(values: { content: string; fileIds: string[] }) {
    try {
      await createComment.mutateAsync(values)
      push(ru.comments.created, 'success')
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleSaveComment(commentId: string, content: string) {
    try {
      await updateComment.mutateAsync({ commentId, body: { content } })
      setEditingCommentId(null)
      push(ru.comments.updated, 'success')
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleDeleteComment(commentId: string) {
    try {
      await deleteComment.mutateAsync(commentId)
      push(ru.comments.deleted, 'success')
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  function handleDownload(file: FileDto) {
    downloadFile.mutate(
      { id: file.id, name: file.originalName },
      { onError: (error) => push(errorMessage(error), 'error') },
    )
  }

  if (assignmentQuery.isLoading) {
    return <LoadingState label={ru.common.loading} />
  }

  if (assignmentQuery.isError) {
    const status = toApiError(assignmentQuery.error).status
    if (status === 404 || status === 403) {
      return <ErrorState message={errorMessage(assignmentQuery.error)} />
    }
    return <ErrorState message={ru.misc.pageError} onRetry={() => void assignmentQuery.refetch()} />
  }

  if (!assignment) {
    return <ErrorState message={ru.misc.pageError} onRetry={() => void assignmentQuery.refetch()} />
  }

  return (
    <div className="mx-auto max-w-3xl space-y-6">
      <Link
        to={`/teams/${teamId}/channels/${channelId}?tab=assignments`}
        className="inline-flex items-center gap-1.5 text-sm text-ink-600 transition hover:text-ink-900"
      >
        <ArrowLeft className="h-4 w-4" aria-hidden="true" />
        {ru.assignments.backToChannel}
      </Link>

      <article className="rounded-2xl border border-line bg-surface p-6">
        <div className="flex items-start justify-between gap-3">
          <div className="flex items-center gap-3">
            <Avatar name={assignment.author.displayName} />
            <div>
              <p className="text-sm font-medium text-ink-900">{assignment.author.displayName}</p>
              <p className="text-xs text-ink-600">{formatDateTime(assignment.createdAtUtc)}</p>
            </div>
          </div>
          {canManage ? (
            <div className="flex items-center gap-2">
              <Button variant="secondary" size="sm" onClick={() => setIsEditorOpen(true)}>
                <Pencil className="h-4 w-4" aria-hidden="true" />
                {ru.common.edit}
              </Button>
              <Button
                variant="ghost"
                size="sm"
                className="text-danger hover:bg-danger/10 hover:text-danger"
                onClick={() => setIsDeleteOpen(true)}
              >
                <Trash2 className="h-4 w-4" aria-hidden="true" />
                {ru.common.delete}
              </Button>
            </div>
          ) : null}
        </div>

        <h1 className="mt-4 break-words text-2xl font-semibold text-ink-900">{assignment.title}</h1>

        <div className="mt-3 flex flex-wrap items-center gap-2 text-xs text-ink-600">
          <CalendarClock className="h-4 w-4" aria-hidden="true" />
          <span>{ru.assignments.deadline}:</span>
          <span className="text-ink-900">
            {assignment.deadlineUtc
              ? formatDateTime(assignment.deadlineUtc)
              : ru.assignments.noDeadline}
          </span>
          <Badge tone="neutral">
            {assignment.submissionCount} {ru.assignments.submittedCount}
          </Badge>
        </div>

        <p className="mt-4 whitespace-pre-line break-words text-sm text-ink-900">
          {assignment.description}
        </p>

        {assignment.files.length > 0 ? (
          <div className="mt-4">
            <AttachmentList
              files={assignment.files}
              onDownload={handleDownload}
              isDownloading={downloadFile.isPending}
            />
          </div>
        ) : null}
      </article>

      {submissionQuery.isLoading ? (
        <LoadingState label={ru.common.loading} />
      ) : submissionQuery.isError ? (
        <ErrorState message={ru.misc.pageError} onRetry={() => void submissionQuery.refetch()} />
      ) : submission ? (
        <SubmissionStatusPanel
          submission={submission}
          canSubmit={Boolean(user)}
          isWithdrawing={withdrawSubmission.isPending}
          onOpenSubmit={() => setIsSubmitOpen(true)}
          onWithdraw={() => void handleWithdraw()}
          onDownload={handleDownload}
          isDownloading={downloadFile.isPending}
        />
      ) : null}

      {canReview ? (
        <div>
          {submissionsQuery.isLoading ? (
            <LoadingState label={ru.common.loading} />
          ) : submissionsQuery.isError ? (
            <ErrorState
              message={ru.misc.pageError}
              onRetry={() => void submissionsQuery.refetch()}
            />
          ) : (
            <SubmissionsTable
              submissions={submissionsQuery.data?.items ?? []}
              status={submissionsStatus}
              onStatusChange={handleFilterChange}
              page={submissionsQuery.data?.page ?? submissionsPage}
              pageSize={submissionsQuery.data?.pageSize ?? SUBMISSIONS_PAGE_SIZE}
              totalCount={submissionsQuery.data?.totalCount ?? 0}
              onPageChange={setSubmissionsPage}
              canGrade={canReview}
              currentUserId={user?.id ?? null}
              isAdmin={isAdminUser(user)}
              onGrade={setGradeTarget}
              onReturn={setReturnTarget}
            />
          )}
        </div>
      ) : null}

      <section className="rounded-2xl border border-line bg-surface p-6">
        <h2 className="text-lg font-medium text-ink-900">{ru.assignments.discussion}</h2>

        <div className="mt-4">
          {commentsQuery.isLoading ? (
            <LoadingState label={ru.common.loading} />
          ) : commentsQuery.isError ? (
            <ErrorState message={ru.misc.pageError} onRetry={() => void commentsQuery.refetch()} />
          ) : (
            <CommentList
              comments={comments}
              totalCount={totalCount}
              hasNextPage={commentsQuery.hasNextPage ?? false}
              isFetchingNextPage={commentsQuery.isFetchingNextPage}
              onLoadMore={() => void commentsQuery.fetchNextPage()}
              renderItem={(comment) => (
                <CommentItem
                  comment={comment}
                  canEdit={canEditComment(comment, user, team)}
                  isEditing={editingCommentId === comment.id}
                  isSaving={updateComment.isPending}
                  onStartEdit={() => setEditingCommentId(comment.id)}
                  onCancelEdit={() => setEditingCommentId(null)}
                  onSave={(content) => handleSaveComment(comment.id, content)}
                  onDelete={() => void handleDeleteComment(comment.id)}
                  onDownload={handleDownload}
                  isDownloading={downloadFile.isPending}
                />
              )}
            />
          )}
        </div>

        <div className="mt-6 border-t border-line pt-5">
          <CommentComposer
            onUpload={(file) => uploadFile.mutateAsync(file)}
            onSubmit={handleCreateComment}
            isSubmitting={createComment.isPending}
          />
        </div>
      </section>

      <AssignmentEditorDialog
        open={isEditorOpen}
        mode="edit"
        initial={assignment}
        onUpload={(file) => uploadFile.mutateAsync(file)}
        onSubmit={handleUpdateAssignment}
        onClose={() => setIsEditorOpen(false)}
      />

      <SubmitWorkDialog
        open={isSubmitOpen}
        mode={isResubmit ? 'resubmit' : 'submit'}
        onUpload={(file) => uploadFile.mutateAsync(file)}
        onSubmit={handleSubmitWork}
        onClose={() => setIsSubmitOpen(false)}
      />

      <GradeDialog
        open={gradeTarget !== null}
        studentName={gradeTarget?.student.displayName ?? ''}
        onSubmit={handleGrade}
        onClose={() => setGradeTarget(null)}
      />

      <ReturnDialog
        open={returnTarget !== null}
        studentName={returnTarget?.student.displayName ?? ''}
        onSubmit={handleReturn}
        onClose={() => setReturnTarget(null)}
      />

      <ConfirmDialog
        open={isDeleteOpen}
        title={ru.assignments.delete}
        description={ru.assignments.deleteConfirm}
        confirmLabel={ru.common.delete}
        isConfirming={deleteAssignment.isPending}
        onConfirm={() => void handleDeleteAssignment()}
        onClose={() => setIsDeleteOpen(false)}
      />
    </div>
  )
}