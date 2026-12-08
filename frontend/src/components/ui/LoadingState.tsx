export interface LoadingStateProps {
  label?: string
}

export function LoadingState({ label }: LoadingStateProps) {
  return (
    <div className="flex flex-col items-center justify-center gap-3 p-8 text-ink-600" role="status">
      <span
        aria-hidden="true"
        className="h-8 w-8 animate-spin rounded-full border-2 border-line border-t-primary-600"
      />
      {label ? <p className="text-sm">{label}</p> : null}
    </div>
  )
}