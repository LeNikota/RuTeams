import { useEffect, useState } from 'react'
import { MoreHorizontal, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { useToast } from '@/components/feedback/ToastProvider'
import { AssignmentCard } from '@/components/assignments/AssignmentCard'
import { AssignmentEditorDialog } from '@/components/assignments/AssignmentEditorDialog'
import { ChannelFormDialog } from '@/components/channels/ChannelFormDialog'
import { PostCard } from '@/components/posts/PostCard'
import { PostEditorDialog } from '@/components/posts/PostEditorDialog'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { IconButton } from '@/components/ui/IconButton'
import { LoadingState } from '@/components/ui/LoadingState'
import { Pagination } from '@/components/ui/Pagination'
import { Tabs } from '@/components/ui/Tabs'
import {
  useAssignmentsQuery,
  useCreateAssignment,
  useDeleteAssignment,
  useUpdateAssignment,
} from '@/hooks/useAssignments'
import { useChannelQuery, useDeleteChannel, useUpdateChannel } from '@/hooks/useChannels'
import { useDownloadFile, useUploadFile } from '@/hooks/useFiles'
import { useCreatePost, useDeletePost, usePostsQuery, useUpdatePost } from '@/hooks/usePosts'
import { errorMessage } from '@/domain/errors'
import { ru } from '@/domain/labels'
import { canEditPost, canManageAssignments, canManageChannels } from '@/domain/permissions'
import { useTeamOutlet } from '@/pages/teams/TeamLayout'
import type { AssignmentDto } from '@/types/assignment'
import type { AssignmentEditorValues } from '@/components/assignments/AssignmentEditorDialog'
import type { PostDto } from '@/types/post'

const PAGE_SIZE = 20

const TAB_ITEMS = [
  { value: 'posts', label: ru.channels.postsTab },
  { value: 'assignments', label: ru.channels.assignmentsTab },
]

export function ChannelPage() {
  const { teamId = '', channelId = '' } = useParams()
  const { team, user } = useTeamOutlet()
  const navigate = useNavigate()
  const { push } = useToast()
  const [searchParams, setSearchParams] = useSearchParams()

  const tab = searchParams.get('tab') === 'assignments' ? 'assignments' : 'posts'
  const [postsPage, setPostsPage] = useState(1)
  const [assignmentsPage, setAssignmentsPage] = useState(1)

  useEffect(() => {
    setPostsPage(1)
    setAssignmentsPage(1)
  }, [channelId])

  const channelQuery = useChannelQuery(channelId)
  const postsQuery = usePostsQuery(channelId, postsPage, PAGE_SIZE)
  const assignmentsQuery = useAssignmentsQuery(channelId, assignmentsPage, PAGE_SIZE)
  const uploadFile = useUploadFile()
  const downloadFile = useDownloadFile()
  const createPost = useCreatePost(channelId)
  const updatePost = useUpdatePost(channelId)
  const deletePost = useDeletePost(channelId)
  const createAssignment = useCreateAssignment(channelId)
  const updateAssignment = useUpdateAssignment(channelId)
  const deleteAssignment = useDeleteAssignment(channelId)
  const updateChannel = useUpdateChannel(teamId)
  const deleteChannel = useDeleteChannel(teamId)

  const [isEditorOpen, setIsEditorOpen] = useState(false)
  const [editingPost, setEditingPost] = useState<PostDto | null>(null)
  const [postToDelete, setPostToDelete] = useState<PostDto | null>(null)
  const [isAssignmentEditorOpen, setIsAssignmentEditorOpen] = useState(false)
  const [editingAssignment, setEditingAssignment] = useState<AssignmentDto | null>(null)
  const [assignmentToDelete, setAssignmentToDelete] = useState<AssignmentDto | null>(null)
  const [isRenameOpen, setIsRenameOpen] = useState(false)
  const [isDeleteChannelOpen, setIsDeleteChannelOpen] = useState(false)
  const [isMenuOpen, setIsMenuOpen] = useState(false)

  const channel = channelQuery.data
  const canManageChannel = canManageChannels(team, user)
  const canManageAssignmentsNow = canManageAssignments(team, user)
  const posts = postsQuery.data?.items ?? []
  const postsTotal = postsQuery.data?.totalCount ?? 0
  const assignments = assignmentsQuery.data?.items ?? []
  const assignmentsTotal = assignmentsQuery.data?.totalCount ?? 0

  function changeTab(value: string) {
    setSearchParams(value === 'posts' ? {} : { tab: value })
  }

  function openCreatePost() {
    setEditingPost(null)
    setIsEditorOpen(true)
  }

  function openEditPost(post: PostDto) {
    setEditingPost(post)
    setIsEditorOpen(true)
  }

  function openCreateAssignment() {
    setEditingAssignment(null)
    setIsAssignmentEditorOpen(true)
  }

  function openEditAssignment(assignment: AssignmentDto) {
    setEditingAssignment(assignment)
    setIsAssignmentEditorOpen(true)
  }

  function openAssignment(assignment: AssignmentDto) {
    navigate(`/teams/${teamId}/channels/${channelId}/assignments/${assignment.id}`)
  }

  async function handleEditorSubmit(values: { title: string; content: string; fileIds: string[] }) {
    if (editingPost) {
      await updatePost.mutateAsync({ postId: editingPost.id, body: values })
      push(ru.posts.updated, 'success')
      return
    }
    await createPost.mutateAsync(values)
    push(ru.posts.created, 'success')
  }

  async function handleDeletePost() {
    if (!postToDelete) return
    try {
      await deletePost.mutateAsync(postToDelete.id)
      push(ru.posts.deleted, 'success')
      setPostToDelete(null)
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleAssignmentSubmit(values: AssignmentEditorValues) {
    if (editingAssignment) {
      await updateAssignment.mutateAsync({ assignmentId: editingAssignment.id, body: values })
      push(ru.assignments.updated, 'success')
      return
    }
    await createAssignment.mutateAsync(values)
    push(ru.assignments.created, 'success')
  }

  async function handleDeleteAssignment() {
    if (!assignmentToDelete) return
    try {
      await deleteAssignment.mutateAsync(assignmentToDelete.id)
      push(ru.assignments.deleted, 'success')
      setAssignmentToDelete(null)
    } catch (error) {
      push(errorMessage(error), 'error')
    }
  }

  async function handleRename(name: string) {
    await updateChannel.mutateAsync({ channelId, body: { name } })
    push(ru.channels.renamed, 'success')
  }

  async function handleDeleteChannel() {
    try {
      await deleteChannel.mutateAsync(channelId)
      push(ru.channels.deleted, 'success')
      navigate(`/teams/${teamId}`, { replace: true })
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

  if (channelQuery.isLoading) {
    return <LoadingState label={ru.common.loading} />
  }

  if (channelQuery.isError || !channel) {
    return <ErrorState message={ru.misc.pageError} onRetry={() => void channelQuery.refetch()} />
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="min-w-0">
          <h2 className="truncate text-2xl font-semibold text-ink-900">{channel.name}</h2>
          <p className="mt-1 text-sm text-ink-600">{ru.channels.title}</p>
        </div>

        <div className="flex items-center gap-2">
          {tab === 'posts' ? (
            <Button onClick={openCreatePost}>
              <Plus className="h-4 w-4" aria-hidden="true" />
              {ru.posts.new}
            </Button>
          ) : canManageAssignmentsNow ? (
            <Button onClick={openCreateAssignment}>
              <Plus className="h-4 w-4" aria-hidden="true" />
              {ru.assignments.new}
            </Button>
          ) : null}
          {canManageChannel ? (
            <div className="relative">
              <IconButton
                label={ru.channels.manage}
                variant="secondary"
                onClick={() => setIsMenuOpen((value) => !value)}
              >
                <MoreHorizontal className="h-4 w-4" aria-hidden="true" />
              </IconButton>
              {isMenuOpen ? (
                <>
                  <div
                    className="fixed inset-0 z-10"
                    aria-hidden="true"
                    onClick={() => setIsMenuOpen(false)}
                  />
                  <div className="absolute right-0 top-full z-20 mt-1 w-48 overflow-hidden rounded-xl border border-line bg-surface py-1 shadow-lg">
                    <button
                      type="button"
                      onClick={() => {
                        setIsMenuOpen(false)
                        setIsRenameOpen(true)
                      }}
                      className="flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-ink-900 transition hover:bg-canvas"
                    >
                      <Pencil className="h-4 w-4 text-ink-600" aria-hidden="true" />
                      {ru.channels.rename}
                    </button>
                    <button
                      type="button"
                      onClick={() => {
                        setIsMenuOpen(false)
                        setIsDeleteChannelOpen(true)
                      }}
                      className="flex w-full items-center gap-2 px-3 py-2 text-left text-sm text-danger transition hover:bg-danger/10"
                    >
                      <Trash2 className="h-4 w-4" aria-hidden="true" />
                      {ru.channels.delete}
                    </button>
                  </div>
                </>
              ) : null}
            </div>
          ) : null}
        </div>
      </div>

      <Tabs items={TAB_ITEMS} value={tab} onChange={changeTab} />

      {tab === 'posts' ? (
        <div className="space-y-4">
          {postsQuery.isLoading ? (
            <LoadingState label={ru.common.loading} />
          ) : postsQuery.isError ? (
            <ErrorState message={ru.misc.pageError} onRetry={() => void postsQuery.refetch()} />
          ) : posts.length === 0 ? (
            <EmptyState
              title={ru.posts.empty}
              action={
                <Button onClick={openCreatePost}>
                  <Plus className="h-4 w-4" aria-hidden="true" />
                  {ru.posts.new}
                </Button>
              }
            />
          ) : (
            <div className="space-y-4">
              {posts.map((post) => (
                <PostCard
                  key={post.id}
                  post={post}
                  canEdit={canEditPost(post, user, team)}
                  onOpen={(selected) =>
                    navigate(`/teams/${teamId}/channels/${channelId}/posts/${selected.id}`)
                  }
                  onEdit={openEditPost}
                  onDelete={(selected) => setPostToDelete(selected)}
                  onDownload={handleDownload}
                  isDownloading={downloadFile.isPending}
                />
              ))}
            </div>
          )}

          {postsTotal > 0 ? (
            <Pagination
              page={postsPage}
              pageSize={PAGE_SIZE}
              totalCount={postsTotal}
              onChange={setPostsPage}
            />
          ) : null}
        </div>
      ) : (
        <div className="space-y-4">
          {assignmentsQuery.isLoading ? (
            <LoadingState label={ru.common.loading} />
          ) : assignmentsQuery.isError ? (
            <ErrorState
              message={ru.misc.pageError}
              onRetry={() => void assignmentsQuery.refetch()}
            />
          ) : assignments.length === 0 ? (
            <EmptyState
              title={ru.assignments.empty}
              action={
                canManageAssignmentsNow ? (
                  <Button onClick={openCreateAssignment}>
                    <Plus className="h-4 w-4" aria-hidden="true" />
                    {ru.assignments.new}
                  </Button>
                ) : undefined
              }
            />
          ) : (
            <div className="space-y-4">
              {assignments.map((assignment) => (
                <AssignmentCard
                  key={assignment.id}
                  assignment={assignment}
                  canManage={canManageAssignmentsNow}
                  onOpen={openAssignment}
                  onEdit={openEditAssignment}
                  onDelete={(selected) => setAssignmentToDelete(selected)}
                />
              ))}
            </div>
          )}

          {assignmentsTotal > 0 ? (
            <Pagination
              page={assignmentsPage}
              pageSize={PAGE_SIZE}
              totalCount={assignmentsTotal}
              onChange={setAssignmentsPage}
            />
          ) : null}
        </div>
      )}

      <PostEditorDialog
        open={isEditorOpen}
        mode={editingPost ? 'edit' : 'create'}
        initial={editingPost ?? undefined}
        onUpload={(file) => uploadFile.mutateAsync(file)}
        onSubmit={handleEditorSubmit}
        onClose={() => setIsEditorOpen(false)}
      />

      <AssignmentEditorDialog
        open={isAssignmentEditorOpen}
        mode={editingAssignment ? 'edit' : 'create'}
        initial={editingAssignment ?? undefined}
        onUpload={(file) => uploadFile.mutateAsync(file)}
        onSubmit={handleAssignmentSubmit}
        onClose={() => setIsAssignmentEditorOpen(false)}
      />

      <ConfirmDialog
        open={postToDelete !== null}
        title={ru.posts.delete}
        description={ru.posts.deleteConfirm}
        confirmLabel={ru.common.delete}
        isConfirming={deletePost.isPending}
        onConfirm={() => void handleDeletePost()}
        onClose={() => setPostToDelete(null)}
      />

      <ConfirmDialog
        open={assignmentToDelete !== null}
        title={ru.assignments.delete}
        description={ru.assignments.deleteConfirm}
        confirmLabel={ru.common.delete}
        isConfirming={deleteAssignment.isPending}
        onConfirm={() => void handleDeleteAssignment()}
        onClose={() => setAssignmentToDelete(null)}
      />

      <ChannelFormDialog
        open={isRenameOpen}
        mode="edit"
        initialName={channel.name}
        onSubmit={handleRename}
        onClose={() => setIsRenameOpen(false)}
      />

      <ConfirmDialog
        open={isDeleteChannelOpen}
        title={ru.channels.delete}
        description={ru.channels.deleteConfirm}
        confirmLabel={ru.common.delete}
        isConfirming={deleteChannel.isPending}
        onConfirm={() => void handleDeleteChannel()}
        onClose={() => setIsDeleteChannelOpen(false)}
      />
    </div>
  )
}