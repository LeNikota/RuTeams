import { useState } from 'react'
import { Send } from 'lucide-react'
import { FilePicker } from '@/components/files/FilePicker'
import { Button } from '@/components/ui/Button'
import { TextArea } from '@/components/ui/TextArea'
import { ru } from '@/domain/labels'
import { COMMENT_MAX, validateMaxLength, validateRequired } from '@/domain/validation'
import type { FileDto } from '@/types/file'

export interface CommentComposerValues {
  content: string
  fileIds: string[]
}

export interface CommentComposerProps {
  onUpload: (file: File) => Promise<FileDto>
  onSubmit: (values: CommentComposerValues) => Promise<void>
  isSubmitting?: boolean
}

export function CommentComposer({ onUpload, onSubmit, isSubmitting = false }: CommentComposerProps) {
  const [content, setContent] = useState('')
  const [files, setFiles] = useState<FileDto[]>([])
  const [error, setError] = useState<string | undefined>()

  async function handleUpload(file: File): Promise<FileDto> {
    const uploaded = await onUpload(file)
    setFiles((current) => [...current, uploaded])
    return uploaded
  }

  async function handleSubmit() {
    const validationError =
      validateRequired(content, ru.comments.content) ??
      validateMaxLength(content, COMMENT_MAX, ru.comments.content)
    setError(validationError ?? undefined)
    if (validationError) return

    try {
      await onSubmit({ content: content.trim(), fileIds: files.map((file) => file.id) })
      setContent('')
      setFiles([])
    } catch {
      return
    }
  }

  return (
    <div className="space-y-3">
      <TextArea
        label={ru.comments.content}
        value={content}
        error={error}
        maxLength={COMMENT_MAX}
        rows={3}
        placeholder={ru.comments.placeholder}
        onChange={(event) => setContent(event.target.value)}
      />
      <FilePicker
        files={files}
        onUpload={handleUpload}
        onRemove={(fileId) => setFiles((current) => current.filter((file) => file.id !== fileId))}
        disabled={isSubmitting}
      />
      <div className="flex justify-end">
        <Button isLoading={isSubmitting} disabled={!content.trim()} onClick={() => void handleSubmit()}>
          <Send className="h-4 w-4" aria-hidden="true" />
          {ru.comments.send}
        </Button>
      </div>
    </div>
  )
}