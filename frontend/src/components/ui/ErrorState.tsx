import { Button } from '@/components/ui/Button'
import { ru } from '@/domain/labels'

export interface ErrorStateProps {
  message: string
  onRetry?: () => void
}

export function ErrorState({ message, onRetry }: ErrorStateProps) {
  return (
    <div className="w-full max-w-md rounded-3xl bg-surface p-8 text-center shadow-xl">
      <p className="text-sm text-ink-900">{message}</p>
      {onRetry ? (
        <Button variant="secondary" size="sm" className="mt-4" onClick={onRetry}>
          {ru.common.retry}
        </Button>
      ) : null}
    </div>
  )
}