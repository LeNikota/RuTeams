import { initials } from '@/domain/format'

type AvatarSize = 'sm' | 'md' | 'lg'

type AvatarTone = 'primary' | 'inverse'

export interface AvatarProps {
  name: string
  size?: AvatarSize
  tone?: AvatarTone
  className?: string
}

const SIZES: Record<AvatarSize, string> = {
  sm: 'h-9 w-9 text-xs',
  md: 'h-11 w-11 text-sm',
  lg: 'h-14 w-14 text-base',
}

const TONES: Record<AvatarTone, string> = {
  primary: 'bg-primary-50 text-primary-700',
  inverse: 'bg-navy-800 text-white',
}

export function Avatar({ name, size = 'md', tone = 'primary', className = '' }: AvatarProps) {
  return (
    <span
      aria-hidden="true"
      className={`inline-flex shrink-0 items-center justify-center rounded-full font-semibold ${SIZES[size]} ${TONES[tone]} ${className}`}
    >
      {initials(name)}
    </span>
  )
}