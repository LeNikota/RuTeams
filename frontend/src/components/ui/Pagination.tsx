import { ChevronLeft, ChevronRight } from 'lucide-react'
import { Button } from '@/components/ui/Button'
import { ru, paginationSummary } from '@/domain/labels'

export interface PaginationProps {
  page: number
  pageSize: number
  totalCount: number
  onChange: (page: number) => void
}

export function Pagination({ page, pageSize, totalCount, onChange }: PaginationProps) {
  const totalPages = pageSize > 0 ? Math.max(1, Math.ceil(totalCount / pageSize)) : 1
  const isFirst = page <= 1
  const isLast = page >= totalPages

  return (
    <div className="flex flex-wrap items-center justify-between gap-3">
      <Button
        variant="secondary"
        size="sm"
        disabled={isFirst}
        onClick={() => onChange(page - 1)}
      >
        <ChevronLeft className="h-4 w-4" aria-hidden="true" />
        {ru.common.back}
      </Button>
      <p className="text-sm text-ink-600">{paginationSummary(page, totalPages, totalCount)}</p>
      <Button
        variant="secondary"
        size="sm"
        disabled={isLast}
        onClick={() => onChange(page + 1)}
      >
        {ru.common.next}
        <ChevronRight className="h-4 w-4" aria-hidden="true" />
      </Button>
    </div>
  )
}