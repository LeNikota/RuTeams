import type { ReactNode } from 'react'

export interface EmptyStateProps {
  title: string
  description?: string
  action?: ReactNode
}

export function EmptyState({ title, description, action }: EmptyStateProps) {
  return (
    <div className="flex flex-col items-center justify-center gap-2 rounded-2xl border border-dashed border-line bg-canvas/60 px-6 py-12 text-center">
      <p className="text-base font-medium text-ink-900">{title}</p>
      {description ? <p className="max-w-md text-sm text-ink-600">{description}</p> : null}
      {action ? <div className="mt-3">{action}</div> : null}
    </div>
  )
}