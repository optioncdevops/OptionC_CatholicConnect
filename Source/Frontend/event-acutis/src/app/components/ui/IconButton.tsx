import type { ButtonHTMLAttributes, ReactNode, Ref } from 'react'
import { cn } from '@app/utilities/cn'

export interface IconButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  /** Accessible name: an icon-only control must have one. */
  label: string
  icon: ReactNode
  size?: 'sm' | 'md'
  tone?: 'neutral' | 'danger' | 'primary'
  /** A count shown on the corner (an unread count): nothing when it is missing or 0, `99+` above 99. Put the count in `label` too. */
  badge?: number
  ref?: Ref<HTMLButtonElement>
}

/** The text of a corner count. */
const badgeText = (count: number): string => (count > 99 ? '99+' : String(count))

const TONE = {
  neutral: 'text-fg-muted hover:bg-surface-muted hover:text-fg',
  danger: 'text-danger-600 hover:bg-danger-50 dark:hover:bg-danger-700/20',
  primary: 'text-primary-600 hover:bg-primary-50 dark:text-primary-300 dark:hover:bg-primary-950',
}

export function IconButton({ label, icon, size = 'md', tone = 'neutral', badge, className, type = 'button', ref, ...rest }: IconButtonProps) {
  return (
    <button
      ref={ref}
      type={type}
      aria-label={label}
      title={label}
      className={cn('relative inline-flex items-center justify-center rounded-md transition-colors disabled:pointer-events-none disabled:opacity-50', size === 'sm' ? 'size-8' : 'size-10', TONE[tone], className)}
      {...rest}
    >
      {icon}
      {badge !== undefined && badge > 0 && (
        <span className="absolute -right-0.5 -top-0.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-danger-600 px-1 text-[10px] font-semibold leading-none text-white" aria-hidden>{badgeText(badge)}</span>
      )}
    </button>
  )
}
