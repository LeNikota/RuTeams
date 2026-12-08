import { ru } from '@/domain/labels'

export interface ComingSoonPageProps {
  title: string
  message?: string
}

export function ComingSoonPage({ title, message = ru.misc.assignmentsComingSoon }: ComingSoonPageProps) {
  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="text-3xl font-semibold text-ink-900">{title}</h1>
      <div className="mt-6 rounded-2xl border border-dashed border-line bg-canvas/60 px-6 py-12 text-center">
        <p className="text-sm text-ink-600">{message}</p>
      </div>
    </div>
  )
}