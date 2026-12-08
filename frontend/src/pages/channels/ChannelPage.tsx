import { useEffect, useState } from 'react'
import { MoreHorizontal, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { useToast } from '@/components/feedback/ToastProvider'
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
import { useChannelQuery, useDeleteChannel, useUpdateChannel } from '@/hooks/useChannels'
import { useDownloadFile, useUploadFile } from '@/hooks/useFiles'
import { useCreatePost, useDeletePost, usePostsQuery, useUpdatePost } from '@/hooks/usePosts'
import { errorMessage } from '@/domain/errors'
import { ru } from '@/domain/labels'
import { canEditPost, canManageChannels } from '@/domain/permissions'
import { useTeamOutlet } from '@/pages/teams/TeamLayout'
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
  const [page, setPage] = useState(1)

  useEffect(() => {
    setPage(1)
  }, [channelId])

  const channelQuery = useChannelQuery(channelId)
  const postsQuery = usePostsQuery(channelId, page, PAGE_SIZE)
  const uploadFile = useUploadFile()
  const downloadFile = useDownloadFile()
  const createPost = useCreatePost(channelId)
  const updatePost = useUpdatePost(channelId)
  const deletePost = useDeletePost(channelId)
  const updateChannel = useUpdateChannel(teamId)
  const deleteChannel = useDeleteChannel(teamId)

  const [isEditorOpen, setIsEditorOpen] = useState(false)
  const [editingPost, setEditingPost] = useState<PostDto | null>(null)
  const [postToDelete, setPostToDelete] = useState<PostDto | null>(null)
  const [isRenameOpen, setIsRenameOpen] = useState(false)
  const [isDeleteChannelOpen, setIsDeleteChannelOpen] = useState(false)
  const [isMenuOpen, setIsMenuOpen] = useState(false)

  const channel = channelQuery.data
  const canManage = canManageChannels(team, user)
  const posts = postsQuery.data?.items ?? []
  const totalCount = postsQuery.data?.totalCount ?? 0

  function changeTab(value: string) {
    setSearchParams(value === 'posts' ? {} : { tab: value })
  }

  function openCreate() {
    setEditingPost(null)
    setIsEditorOpen(true)
  }

  function openEdit(post: PostDto) {
    setEditingPost(post)
    setIsEditorOpen(true)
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
    return (
      <ErrorState
        message={ru.misc.pageError}
        onRetry={() => void channelQuery.refetch()}
      />
    )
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
            <Button onClick={openCreate}>
              <Plus className="h-4 w-4" aria-hidden="true" />
              {ru.posts.new}
            </Button>
          ) : null}
          {canManage ? (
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
                <Button onClick={openCreate}>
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
                  onEdit={openEdit}
                  onDelete={(selected) => setPostToDelete(selected)}
                  onDownload={handleDownload}
                  isDownloading={downloadFile.isPending}
                />
              ))}
            </div>
          )}

          {totalCount > 0 ? (
            <Pagination page={page} pageSize={PAGE_SIZE} totalCount={totalCount} onChange={setPage} />
          ) : null}
        </div>
      ) : (
        <div className="rounded-2xl border border-dashed border-line bg-canvas/60 px-6 py-12 text-center">
          <h3 className="text-lg font-medium text-ink-900">{ru.channels.assignmentsTab}</h3>
          <p className="mt-1 text-sm text-ink-600">{ru.channels.pageComingSoon}</p>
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

      <ConfirmDialog
        open={postToDelete !== null}
        title={ru.posts.delete}
        description={ru.posts.deleteConfirm}
        confirmLabel={ru.common.delete}
        isConfirming={deletePost.isPending}
        onConfirm={() => void handleDeletePost()}
        onClose={() => setPostToDelete(null)}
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