import { Fragment } from 'react'
import type { ReactNode } from 'react'
import { Button } from '@/components/ui/Button'
import { ru } from '@/domain/labels'
import type { CommentDto } from '@/types/comment'

export interface CommentListProps {
  comments: CommentDto[]
  totalCount: number
  hasNextPage: boolean
  isFetchingNextPage: boolean
  onLoadMore: () => void
  renderItem: (comment: CommentDto) => ReactNode
}

export function CommentList({
  comments,
  totalCount,
  hasNextPage,
  isFetchingNextPage,
  onLoadMore,
  renderItem,
}: CommentListProps) {
  if (comments.length === 0) {
    return <p className="py-4 text-sm text-ink-600">{ru.comments.empty}</p>
  }

  return (
    <div>
      <ul className="divide-y divide-line">
        {comments.map((comment) => (
          <Fragment key={comment.id}>{renderItem(comment)}</Fragment>
        ))}
      </ul>
      <div className="mt-4 flex flex-col items-center gap-2">
        {hasNextPage ? (
          <Button variant="secondary" isLoading={isFetchingNextPage} onClick={onLoadMore}>
            {ru.comments.loadMore}
          </Button>
        ) : null}
        <p className="text-xs text-ink-600">{ru.common.shownOf(comments.length, totalCount)}</p>
      </div>
    </div>
  )
}