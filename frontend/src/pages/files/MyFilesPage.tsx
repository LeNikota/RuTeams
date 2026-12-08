import { useRef, useState } from 'react'
import type { ChangeEvent, DragEvent } from 'react'
import { Download, Upload } from 'lucide-react'
import { useDownloadFile, useMyFilesQuery, useUploadFile } from '@/hooks/useFiles'
import { useToast } from '@/components/feedback/ToastProvider'
import { Badge } from '@/components/ui/Badge'
import { Button } from '@/components/ui/Button'
import { EmptyState } from '@/components/ui/EmptyState'
import { ErrorState } from '@/components/ui/ErrorState'
import { IconButton } from '@/components/ui/IconButton'
import { LoadingState } from '@/components/ui/LoadingState'
import { Pagination } from '@/components/ui/Pagination'
import { errorMessage } from '@/domain/errors'
import { MAX_FILE_SIZE_BYTES, validateFile } from '@/domain/fileRules'
import { formatDate, formatFileSize } from '@/domain/format'
import { ru } from '@/domain/labels'

const PAGE_SIZE = 20

export function MyFilesPage() {
  const [page, setPage] = useState(1)
  const { data, isLoading, isError, refetch } = useMyFilesQuery(page, PAGE_SIZE)
  const uploadFile = useUploadFile()
  const downloadFile = useDownloadFile()
  const { push } = useToast()
  const inputRef = useRef<HTMLInputElement>(null)
  const [isDragging, setIsDragging] = useState(false)

  function handleFiles(selected: File[]) {
    if (selected.length === 0) return
    for (const file of selected) {
      const error = validateFile(file)
      if (error) {
        push(error, 'error')
        continue
      }
      uploadFile.mutate(file, {
        onSuccess: () => push(ru.files.uploaded, 'success'),
        onError: (error) => push(errorMessage(error), 'error'),
      })
    }
  }

  function handleInputChange(event: ChangeEvent<HTMLInputElement>) {
    const selected = Array.from(event.target.files ?? [])
    event.target.value = ''
    handleFiles(selected)
  }

  function handleDrop(event: DragEvent<HTMLDivElement>) {
    event.preventDefault()
    setIsDragging(false)
    handleFiles(Array.from(event.dataTransfer.files))
  }

  function handleDownload(file: { id: string; originalName: string }) {
    downloadFile.mutate(
      { id: file.id, name: file.originalName },
      { onError: (error) => push(errorMessage(error), 'error') },
    )
  }

  const files = data?.items ?? []
  const totalCount = data?.totalCount ?? 0

  return (
    <div className="mx-auto max-w-5xl">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-3xl font-semibold text-ink-900">{ru.files.title}</h1>
        <Button isLoading={uploadFile.isPending} onClick={() => inputRef.current?.click()}>
          <Upload className="h-4 w-4" aria-hidden="true" />
          {ru.files.upload}
        </Button>
        <input ref={inputRef} type="file" className="hidden" onChange={handleInputChange} />
      </div>

      <div
        onDragOver={(event) => {
          event.preventDefault()
          setIsDragging(true)
        }}
        onDragLeave={() => setIsDragging(false)}
        onDrop={handleDrop}
        className={`mt-5 rounded-2xl border border-dashed px-6 py-8 text-center text-sm transition ${
          isDragging ? 'border-primary-600 bg-primary-50' : 'border-line bg-canvas/60'
        }`}
      >
        <p className="text-ink-600">{ru.files.dropHint}</p>
        <p className="mt-1 text-xs text-ink-600/70">
          {formatFileSize(MAX_FILE_SIZE_BYTES)}
        </p>
      </div>

      <div className="mt-6">
        {isLoading ? (
          <LoadingState label={ru.common.loading} />
        ) : isError ? (
          <ErrorState message={ru.misc.pageError} onRetry={() => void refetch()} />
        ) : files.length === 0 ? (
          <EmptyState title={ru.files.empty} />
        ) : (
          <div className="overflow-x-auto rounded-2xl border border-line">
            <table className="w-full text-left text-sm">
              <thead className="bg-canvas text-xs uppercase tracking-wide text-ink-600">
                <tr>
                  <th className="px-4 py-3 font-medium">{ru.files.name}</th>
                  <th className="px-4 py-3 font-medium">{ru.files.size}</th>
                  <th className="px-4 py-3 font-medium">{ru.files.uploadedAt}</th>
                  <th className="px-4 py-3 font-medium">{ru.files.status}</th>
                  <th className="px-4 py-3 text-right font-medium">{ru.common.actions}</th>
                </tr>
              </thead>
              <tbody>
                {files.map((file) => (
                  <tr key={file.id} className="border-t border-line">
                    <td className="max-w-[280px] truncate px-4 py-3 font-medium text-ink-900">
                      {file.originalName}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-ink-600">
                      {formatFileSize(file.sizeBytes)}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-ink-600">
                      {formatDate(file.createdAtUtc)}
                    </td>
                    <td className="px-4 py-3">
                      <Badge tone={file.isAttached ? 'success' : 'neutral'}>
                        {file.isAttached ? ru.files.attached : ru.files.notAttached}
                      </Badge>
                    </td>
                    <td className="px-4 py-3 text-right">
                      <IconButton
                        label={`${ru.common.download}: ${file.originalName}`}
                        disabled={downloadFile.isPending}
                        onClick={() => handleDownload(file)}
                      >
                        <Download className="h-4 w-4" aria-hidden="true" />
                      </IconButton>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {files.length > 0 ? (
        <div className="mt-5">
          <Pagination page={page} pageSize={PAGE_SIZE} totalCount={totalCount} onChange={setPage} />
        </div>
      ) : null}
    </div>
  )
}