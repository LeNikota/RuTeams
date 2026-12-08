import { Download, Paperclip } from 'lucide-react'
import { IconButton } from '@/components/ui/IconButton'
import { formatFileSize } from '@/domain/format'
import { ru } from '@/domain/labels'
import type { FileDto } from '@/types/file'

export interface AttachmentListProps {
  files: FileDto[]
  onDownload: (file: FileDto) => void
  isDownloading?: boolean
}

export function AttachmentList({ files, onDownload, isDownloading = false }: AttachmentListProps) {
  if (files.length === 0) return null

  return (
    <ul className="flex flex-wrap gap-2">
      {files.map((file) => (
        <li
          key={file.id}
          className="inline-flex items-center gap-1.5 rounded-full border border-line bg-canvas py-1 pl-2.5 pr-1 text-xs text-ink-900"
        >
          <Paperclip className="h-3.5 w-3.5 shrink-0 text-ink-600" aria-hidden="true" />
          <span className="max-w-[220px] truncate">{file.originalName}</span>
          <span className="shrink-0 text-ink-600">{formatFileSize(file.sizeBytes)}</span>
          <IconButton
            label={`${ru.common.download}: ${file.originalName}`}
            size="sm"
            disabled={isDownloading}
            onClick={() => onDownload(file)}
          >
            <Download className="h-3.5 w-3.5" aria-hidden="true" />
          </IconButton>
        </li>
      ))}
    </ul>
  )
}