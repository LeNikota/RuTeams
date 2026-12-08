import type { ButtonHTMLAttributes } from 'react'

type IconButtonVariant = 'ghost' | 'secondary' | 'danger'

type IconButtonSize = 'sm' | 'md'

export interface IconButtonProps extends Omit<ButtonHTMLAttributes<HTMLButtonElement>, 'className'> {
  label: string
  variant?: IconButtonVariant
  size?: IconButtonSize
  className?: string
}

const VARIANTS: Record<IconButtonVariant, string> = {
  ghost: 'text-ink-600 hover:bg-canvas hover:text-ink-900',
  secondary: 'border border-line bg-surface text-ink-900 hover:bg-canvas',
  danger: 'text-danger hover:bg-danger/10',
}

const SIZES: Record<IconButtonSize, string> = {
  sm: 'h-8 w-8',
  md: 'h-10 w-10',
}

export function IconButton({
  label,
  variant = 'ghost',
  size = 'md',
  className = '',
  type = 'button',
  children,
  ...rest
}: IconButtonProps) {
  return (
    <button
      type={type}
      aria-label={label}
      title={label}
      className={`inline-flex items-center justify-center rounded-xl transition disabled:cursor-not-allowed disabled:opacity-60 ${VARIANTS[variant]} ${SIZES[size]} ${className}`}
      {...rest}
    >
      {children}
    </button>
  )
}