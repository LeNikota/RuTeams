import { Link } from 'react-router-dom'
import { ru } from '@/domain/labels'

export function NotFoundPage() {
  return (
    <div className="flex min-h-screen items-center justify-center bg-navy-950 px-4">
      <div className="w-full max-w-md rounded-[28px] bg-surface p-10 text-center shadow-xl">
        <h1 className="text-2xl font-semibold text-ink-900">{ru.misc.notFoundTitle}</h1>
        <p className="mt-2 text-sm text-ink-600">{ru.misc.notFoundText}</p>
        <Link
          to="/teams"
          className="mt-6 inline-flex items-center justify-center rounded-xl bg-primary-600 px-4 py-2.5 text-sm font-medium text-white transition hover:bg-primary-700"
        >
          {ru.misc.notFoundAction}
        </Link>
      </div>
    </div>
  )
}