import { useState } from 'react'
import { ArrowLeft, Pencil, Trash2 } from 'lucide-react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { useToast } from '@/components/feedback/ToastProvider'
import { CommentComposer } from '@/components/comments/CommentComposer'
import { CommentItem } from '@/components/comments/CommentItem'
import { CommentList } from '@/components/comments/CommentList'
import { AttachmentList } from '@/components/files/AttachmentList'
import { PostEditorDialog } from '@/components/posts/PostEditorDialog'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { ErrorState } from '@/components/ui/ErrorState'
import { LoadingState } from '@/components/ui/LoadingState'
import { useCreatePostComment, useDeleteComment, usePostCommentsQuery, useUpdateComment } from '@/hooks/useComments'
import { useDownloadFile, useUploadFile } from '@/hooks/useFiles'
import { useDeletePost, usePostQuery, useUpdatePost } from '@/hooks/usePosts'
import { toApiError } from '@/api/errors'
import { errorMessage } from '@/domain/errors'
import { formatDateTime } from '@/domain/format'
import { ru } from '@/domain/labels'
import { canEditComment, canEditPost } from '@/domain/permissions'
import { useTeamOutlet } from '@/pages/teams/TeamLayout'

export function PostDetailPage() {
  const { teamId = '', channelId = '', postId = '' } = useParams()
  const { team, user } = useTeamOutlet()
  const navigate = useNavigate()
  const { push } = useToast()

  const postQuery = usePostQuery(postId)
  const commentsQuery = usePostCommentsQuery(postId)
  const uploadFile = useUploadFile()
  const downloadFile = useDownloadFile()
  const updatePost = useUpdatePost(channelId)
  const deletePost = useDeletePost(channelId)
  const createComment = useCreatePostComment(postId)
  const updateComment = useUpdateComment()
  const deleteComment = useDeleteComment()

  const [isEditorOpen, setIsEditorOpen] = useState(false)
  const [isDeleteOpen, setIsDeleteOpen] = useState(false)
  const [editingCommentId, setEditingCommentId] = useState<string | null>(null)

  const post = postQuery.data
  const comments = commentsQuery.data?.pages.flatMap((page) => page.items) ?? []
  const totalCount = commentsQuery.data?.pages[0]?.totalCount ?? 0
  const canEdit = post ? canEditPost(post, user, team) : false

  async function handleUpdatePost(values: { title: string; content: string; fileIds: string[] }) {
    await updatePost.mutateAsync({ postId, body: values })
    push(ru.posts.updated, 'success')
  }

  async function handleDeletePost() {
    try {
      await deletePost.mutateAsync(postId)
      push(ru.posts.deleted, 'success')
      navigate(`/teams/${teamId}/channels/${channelId}`, { replace: true })
    } catch (error) {
      push(errorMessage(error), 'error')
    }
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

  function handleDownload(file: { id: string; originalName: string }) {
    downloadFile.mutate(
      { id: file.id, name: file.originalName },
      { onError: (error) => push(errorMessage(error), 'error') },
    )
  }

  if (postQuery.isLoading) {
    return <LoadingState label={ru.common.loading} />
  }

  if (postQuery.isError) {
    const status = toApiError(postQuery.error).status
    if (status === 404 || status === 403) {
      return <ErrorState message={errorMessage(postQuery.error)} />
    }
    return <ErrorState message={ru.misc.pageError} onRetry={() => void postQuery.refetch()} />
  }

  if (!post) {
    return <ErrorState message={ru.misc.pageError} onRetry={() => void postQuery.refetch()} />
  }

  return (
    <div className="mx-auto max-w-3xl space-y-6">
      <Link
        to={`/teams/${teamId}/channels/${channelId}`}
        className="inline-flex items-center gap-1.5 text-sm text-ink-600 transition hover:text-ink-900"
      >
        <ArrowLeft className="h-4 w-4" aria-hidden="true" />
        {ru.posts.backToChannel}
      </Link>

      <article className="rounded-2xl border border-line bg-surface p-6">
        <div className="flex items-start justify-between gap-3">
          <div className="flex items-center gap-3">
            <Avatar name={post.author.displayName} />
            <div>
              <p className="text-sm font-medium text-ink-900">{post.author.displayName}</p>
              <p className="text-xs text-ink-600">{formatDateTime(post.createdAtUtc)}</p>
            </div>
          </div>
          {canEdit ? (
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

        <h1 className="mt-4 text-2xl font-semibold text-ink-900">{post.title}</h1>
        <p className="mt-3 whitespace-pre-line break-words text-sm text-ink-900">{post.content}</p>

        {post.files.length > 0 ? (
          <div className="mt-4">
            <AttachmentList
              files={post.files}
              onDownload={handleDownload}
              isDownloading={downloadFile.isPending}
            />
          </div>
        ) : null}
      </article>

      <section className="rounded-2xl border border-line bg-surface p-6">
        <h2 className="text-lg font-medium text-ink-900">{ru.comments.title}</h2>

        <div className="mt-4">
          {commentsQuery.isLoading ? (
            <LoadingState label={ru.common.loading} />
          ) : commentsQuery.isError ? (
            <ErrorState
              message={ru.misc.pageError}
              onRetry={() => void commentsQuery.refetch()}
            />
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

      <PostEditorDialog
        open={isEditorOpen}
        mode="edit"
        initial={post}
        onUpload={(file) => uploadFile.mutateAsync(file)}
        onSubmit={handleUpdatePost}
        onClose={() => setIsEditorOpen(false)}
      />

      <ConfirmDialog
        open={isDeleteOpen}
        title={ru.posts.delete}
        description={ru.posts.deleteConfirm}
        confirmLabel={ru.common.delete}
        isConfirming={deletePost.isPending}
        onConfirm={() => void handleDeletePost()}
        onClose={() => setIsDeleteOpen(false)}
      />
    </div>
  )
}