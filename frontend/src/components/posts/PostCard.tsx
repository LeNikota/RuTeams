import { MessageSquare, Pencil, Trash2 } from 'lucide-react'
import { AttachmentList } from '@/components/files/AttachmentList'
import { Avatar } from '@/components/ui/Avatar'
import { IconButton } from '@/components/ui/IconButton'
import { formatDateTime } from '@/domain/format'
import { pluralizeComments, ru } from '@/domain/labels'
import type { PostDto } from '@/types/post'
import type { FileDto } from '@/types/file'

export interface PostCardProps {
  post: PostDto
  canEdit: boolean
  onOpen: (post: PostDto) => void
  onEdit: (post: PostDto) => void
  onDelete: (post: PostDto) => void
  onDownload: (file: FileDto) => void
  isDownloading?: boolean
}

export function PostCard({
  post,
  canEdit,
  onOpen,
  onEdit,
  onDelete,
  onDownload,
  isDownloading = false,
}: PostCardProps) {
  return (
    <article className="rounded-2xl border border-line bg-surface p-5 transition hover:border-primary-600/40 hover:shadow-lg">
      <div className="flex items-start justify-between gap-3">
        <button
          type="button"
          onClick={() => onOpen(post)}
          className="group min-w-0 flex-1 text-left focus:outline-none focus-visible:ring-2 focus-visible:ring-primary-50"
        >
          <span className="flex items-center gap-2 text-xs text-ink-600">
            <Avatar name={post.author.displayName} size="sm" />
            <span className="truncate font-medium text-ink-900">{post.author.displayName}</span>
            <span aria-hidden="true">·</span>
            <span className="whitespace-nowrap">{formatDateTime(post.createdAtUtc)}</span>
          </span>
          <span className="mt-3 block truncate text-lg font-medium text-ink-900 transition group-hover:text-primary-700">
            {post.title}
          </span>
          <span className="mt-2 line-clamp-4 block whitespace-pre-line text-sm text-ink-600">
            {post.content}
          </span>
        </button>

        {canEdit ? (
          <div className="flex shrink-0 items-center gap-1">
            <IconButton label={ru.posts.edit} size="sm" onClick={() => onEdit(post)}>
              <Pencil className="h-4 w-4" aria-hidden="true" />
            </IconButton>
            <IconButton
              label={ru.posts.delete}
              size="sm"
              className="text-danger hover:bg-danger/10 hover:text-danger"
              onClick={() => onDelete(post)}
            >
              <Trash2 className="h-4 w-4" aria-hidden="true" />
            </IconButton>
          </div>
        ) : null}
      </div>

      <div className="mt-4 flex flex-wrap items-center justify-between gap-3">
        <AttachmentList files={post.files} onDownload={onDownload} isDownloading={isDownloading} />
        <span className="inline-flex items-center gap-1.5 text-xs text-ink-600">
          <MessageSquare className="h-3.5 w-3.5" aria-hidden="true" />
          {pluralizeComments(post.commentsCount)}
        </span>
      </div>
    </article>
  )
}