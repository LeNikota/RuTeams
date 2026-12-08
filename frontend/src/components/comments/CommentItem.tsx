import { useEffect, useState } from 'react'
import { Pencil, Trash2 } from 'lucide-react'
import { AttachmentList } from '@/components/files/AttachmentList'
import { Avatar } from '@/components/ui/Avatar'
import { Button } from '@/components/ui/Button'
import { ConfirmDialog } from '@/components/ui/ConfirmDialog'
import { IconButton } from '@/components/ui/IconButton'
import { TextArea } from '@/components/ui/TextArea'
import { formatDateTime } from '@/domain/format'
import { ru } from '@/domain/labels'
import { COMMENT_MAX, validateMaxLength, validateRequired } from '@/domain/validation'
import type { CommentDto } from '@/types/comment'
import type { FileDto } from '@/types/file'

export interface CommentItemProps {
  comment: CommentDto
  canEdit: boolean
  isEditing: boolean
  isSaving?: boolean
  onStartEdit: () => void
  onCancelEdit: () => void
  onSave: (content: string) => Promise<void>
  onDelete: () => void
  onDownload: (file: FileDto) => void
  isDownloading?: boolean
}

export function CommentItem({
  comment,
  canEdit,
  isEditing,
  isSaving = false,
  onStartEdit,
  onCancelEdit,
  onSave,
  onDelete,
  onDownload,
  isDownloading = false,
}: CommentItemProps) {
  const [draft, setDraft] = useState(comment.content)
  const [error, setError] = useState<string | undefined>()
  const [isConfirmOpen, setIsConfirmOpen] = useState(false)

  useEffect(() => {
    if (!isEditing) setDraft(comment.content)
  }, [comment.content, isEditing])

  async function handleSave() {
    const validationError =
      validateRequired(draft, ru.comments.content) ??
      validateMaxLength(draft, COMMENT_MAX, ru.comments.content)
    setError(validationError ?? undefined)
    if (validationError) return
    try {
      await onSave(draft.trim())
    } catch {
      return
    }
  }

  return (
    <li className="flex gap-3 py-4">
      <Avatar name={comment.author.displayName} size="sm" />
      <div className="min-w-0 flex-1">
        <div className="flex flex-wrap items-center gap-2 text-xs text-ink-600">
          <span className="font-medium text-ink-900">{comment.author.displayName}</span>
          <span aria-hidden="true">·</span>
          <span>{formatDateTime(comment.createdAtUtc)}</span>
        </div>

        {isEditing ? (
          <div className="mt-2 space-y-2">
            <TextArea
              label={ru.comments.editing}
              value={draft}
              error={error}
              maxLength={COMMENT_MAX}
              rows={3}
              autoFocus
              onChange={(event) => setDraft(event.target.value)}
            />
            <div className="flex justify-end gap-2">
              <Button variant="secondary" size="sm" onClick={onCancelEdit} disabled={isSaving}>
                {ru.comments.cancel}
              </Button>
              <Button size="sm" isLoading={isSaving} onClick={() => void handleSave()}>
                {ru.comments.save}
              </Button>
            </div>
          </div>
        ) : (
          <p className="mt-1 whitespace-pre-line break-words text-sm text-ink-900">{comment.content}</p>
        )}

        {comment.files.length > 0 ? (
          <div className="mt-2">
            <AttachmentList files={comment.files} onDownload={onDownload} isDownloading={isDownloading} />
          </div>
        ) : null}

        {canEdit && !isEditing ? (
          <div className="mt-1 flex items-center gap-1">
            <IconButton label={ru.comments.edit} size="sm" onClick={onStartEdit}>
              <Pencil className="h-3.5 w-3.5" aria-hidden="true" />
            </IconButton>
            <IconButton
              label={ru.comments.delete}
              size="sm"
              className="text-danger hover:bg-danger/10 hover:text-danger"
              onClick={() => setIsConfirmOpen(true)}
            >
              <Trash2 className="h-3.5 w-3.5" aria-hidden="true" />
            </IconButton>
          </div>
        ) : null}
      </div>

      <ConfirmDialog
        open={isConfirmOpen}
        title={ru.comments.delete}
        description={ru.comments.deleteConfirm}
        confirmLabel={ru.common.delete}
        onConfirm={() => {
          setIsConfirmOpen(false)
          onDelete()
        }}
        onClose={() => setIsConfirmOpen(false)}
      />
    </li>
  )
}