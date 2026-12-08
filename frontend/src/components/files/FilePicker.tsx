import { useRef, useState } from 'react'
import type { ChangeEvent, DragEvent } from 'react'
import { Paperclip, Upload, X } from 'lucide-react'
import { useToast } from '@/components/feedback/ToastProvider'
import { Button } from '@/components/ui/Button'
import { IconButton } from '@/components/ui/IconButton'
import { errorMessage } from '@/domain/errors'
import { MAX_ATTACHMENTS, validateFileSelection } from '@/domain/fileRules'
import { formatFileSize } from '@/domain/format'
import { ru } from '@/domain/labels'
import type { FileDto } from '@/types/file'

export interface FilePickerProps {
  files: FileDto[]
  onUpload: (file: File) => Promise<FileDto>
  onRemove: (fileId: string) => void
  disabled?: boolean
}

export function FilePicker({ files, onUpload, onRemove, disabled = false }: FilePickerProps) {
  const inputRef = useRef<HTMLInputElement>(null)
  const [isUploading, setIsUploading] = useState(false)
  const [isDragging, setIsDragging] = useState(false)
  const { push } = useToast()

  const isDisabled = disabled || isUploading || files.length >= MAX_ATTACHMENTS

  async function uploadSelection(selected: File[]) {
    if (selected.length === 0) return
    if (files.length + selected.length > MAX_ATTACHMENTS) {
      push(ru.files.tooMany, 'error')
      return
    }
    const selectionError = validateFileSelection(selected)
    if (selectionError) {
      push(selectionError, 'error')
      return
    }

    setIsUploading(true)
    try {
      for (const file of selected) {
        await onUpload(file)
      }
    } catch (error) {
      push(errorMessage(error), 'error')
    } finally {
      setIsUploading(false)
    }
  }

  function handleInputChange(event: ChangeEvent<HTMLInputElement>) {
    const selected = Array.from(event.target.files ?? [])
    event.target.value = ''
    void uploadSelection(selected)
  }

  function handleDrop(event: DragEvent<HTMLDivElement>) {
    event.preventDefault()
    setIsDragging(false)
    if (isDisabled) return
    void uploadSelection(Array.from(event.dataTransfer.files))
  }

  return (
    <div className="space-y-2">
      <div
        onDragOver={(event) => {
          event.preventDefault()
          if (!isDisabled) setIsDragging(true)
        }}
        onDragLeave={() => setIsDragging(false)}
        onDrop={handleDrop}
        className={`flex flex-col items-center gap-2 rounded-xl border border-dashed px-4 py-4 text-center transition ${
          isDragging ? 'border-primary-600 bg-primary-50' : 'border-line bg-canvas/60'
        }`}
      >
        <Button
          variant="secondary"
          size="sm"
          disabled={isDisabled}
          isLoading={isUploading}
          onClick={() => inputRef.current?.click()}
        >
          {isUploading ? null : <Upload className="h-4 w-4" aria-hidden="true" />}
          {isUploading ? ru.files.uploading : ru.files.upload}
        </Button>
        <p className="text-xs text-ink-600">{ru.files.dropHint}</p>
        <input
          ref={inputRef}
          type="file"
          multiple
          className="hidden"
          onChange={handleInputChange}
        />
      </div>

      {files.length > 0 ? (
        <ul className="flex flex-wrap gap-2">
          {files.map((file) => (
            <li
              key={file.id}
              className="inline-flex items-center gap-1.5 rounded-full border border-line bg-surface py-1 pl-2.5 pr-1 text-xs text-ink-900"
            >
              <Paperclip className="h-3.5 w-3.5 shrink-0 text-ink-600" aria-hidden="true" />
              <span className="max-w-[220px] truncate">{file.originalName}</span>
              <span className="shrink-0 text-ink-600">{formatFileSize(file.sizeBytes)}</span>
              <IconButton
                label={ru.files.removeAttachment}
                size="sm"
                disabled={disabled}
                onClick={() => onRemove(file.id)}
              >
                <X className="h-3.5 w-3.5" aria-hidden="true" />
              </IconButton>
            </li>
          ))}
        </ul>
      ) : null}
    </div>
  )
}