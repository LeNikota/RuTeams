import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { FilePicker } from '@/components/files/FilePicker'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { TextArea } from '@/components/ui/TextArea'
import { TextField } from '@/components/ui/TextField'
import { errorMessage, fieldErrors } from '@/domain/errors'
import { ru } from '@/domain/labels'
import { POST_CONTENT_MAX, POST_TITLE_MAX, validateMaxLength, validateRequired } from '@/domain/validation'
import type { FileDto } from '@/types/file'
import type { PostDto } from '@/types/post'

export interface PostEditorValues {
  title: string
  content: string
  fileIds: string[]
}

export interface PostEditorDialogProps {
  open: boolean
  mode: 'create' | 'edit'
  initial?: PostDto
  onUpload: (file: File) => Promise<FileDto>
  onSubmit: (values: PostEditorValues) => Promise<void>
  onClose: () => void
}

const FORM_ID = 'post-editor-form'

export function PostEditorDialog({
  open,
  mode,
  initial,
  onUpload,
  onSubmit,
  onClose,
}: PostEditorDialogProps) {
  const [title, setTitle] = useState('')
  const [content, setContent] = useState('')
  const [files, setFiles] = useState<FileDto[]>([])
  const [titleError, setTitleError] = useState<string | undefined>()
  const [contentError, setContentError] = useState<string | undefined>()
  const [banner, setBanner] = useState<string | null>(null)
  const [isPending, setIsPending] = useState(false)

  useEffect(() => {
    if (!open) return
    setTitle(initial?.title ?? '')
    setContent(initial?.content ?? '')
    setFiles(initial?.files ?? [])
    setTitleError(undefined)
    setContentError(undefined)
    setBanner(null)
  }, [open, initial])

  async function handleUpload(file: File): Promise<FileDto> {
    const uploaded = await onUpload(file)
    setFiles((current) => [...current, uploaded])
    return uploaded
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setBanner(null)

    const nextTitleError =
      validateRequired(title, ru.posts.title) ?? validateMaxLength(title, POST_TITLE_MAX, ru.posts.title)
    const nextContentError =
      validateRequired(content, ru.posts.content) ??
      validateMaxLength(content, POST_CONTENT_MAX, ru.posts.content)
    setTitleError(nextTitleError ?? undefined)
    setContentError(nextContentError ?? undefined)
    if (nextTitleError || nextContentError) return

    setIsPending(true)
    try {
      await onSubmit({
        title: title.trim(),
        content: content.trim(),
        fileIds: files.map((file) => file.id),
      })
      onClose()
    } catch (caught) {
      const errors = fieldErrors(caught)
      setTitleError(errors.title)
      setContentError(errors.content)
      setBanner(errorMessage(caught))
    } finally {
      setIsPending(false)
    }
  }

  return (
    <Modal
      open={open}
      title={mode === 'create' ? ru.posts.newTitle : ru.posts.editTitle}
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose} disabled={isPending}>
            {ru.common.cancel}
          </Button>
          <Button type="submit" form={FORM_ID} isLoading={isPending}>
            {mode === 'create' ? ru.common.create : ru.common.save}
          </Button>
        </>
      }
    >
      <form id={FORM_ID} className="space-y-4" onSubmit={handleSubmit} noValidate>
        {banner ? (
          <div
            role="alert"
            className="rounded-xl border border-danger/30 bg-danger/5 px-4 py-3 text-sm text-danger"
          >
            {banner}
          </div>
        ) : null}
        <TextField
          label={ru.posts.title}
          value={title}
          error={titleError}
          maxLength={POST_TITLE_MAX}
          placeholder={ru.posts.titlePlaceholder}
          autoFocus
          onChange={(event) => setTitle(event.target.value)}
        />
        <div>
          <TextArea
            label={ru.posts.content}
            value={content}
            error={contentError}
            maxLength={POST_CONTENT_MAX}
            rows={6}
            placeholder={ru.posts.contentPlaceholder}
            onChange={(event) => setContent(event.target.value)}
          />
          <p className="mt-1 text-right text-xs text-ink-600">
            {content.length} / {POST_CONTENT_MAX}
          </p>
        </div>
        <div>
          <p className="mb-2 text-sm font-medium text-ink-900">{ru.posts.attachments}</p>
          <FilePicker
            files={files}
            onUpload={handleUpload}
            onRemove={(fileId) => setFiles((current) => current.filter((file) => file.id !== fileId))}
            disabled={isPending}
          />
        </div>
      </form>
    </Modal>
  )
}