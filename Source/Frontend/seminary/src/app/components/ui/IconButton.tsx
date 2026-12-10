import type { ButtonHTMLAttributes, ReactNode, Ref } from 'react'
import { cn } from '@app/utilities/cn'
import { Tooltip, type TooltipSide } from './Tooltip'

export interface IconButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  /** Accessible name: an icon-only control must have one. */
  label: string
  /** The text of the tooltip when it should be shorter than the accessible name (a table row's action shows "Edit", the name says "Edit Fr. John Smith"); defaults to `label`. */
  tip?: string
  icon: ReactNode
  size?: 'xs' | 'sm' | 'md' | 'lg'
  tone?: 'neutral' | 'danger' | 'primary' | 'success' | 'warning' | 'info'
  /** A count shown on the corner (an unread count): nothing when it is missing or 0, `99+` above 99. Put the count in `label` too. */
  badge?: number
  /** True for a button that stands beside form fields (the add and remove pair of a repeating row): a light fill and a border in the tone's own colour, shown at rest, not only on hover. */
  outlined?: boolean
  /** Where the tooltip opens (default `top`): `right` for a button at the left edge of the header, `left` for one at the right edge, so the tip is never cut off. */
  tooltipSide?: TooltipSide
  ref?: Ref<HTMLButtonElement>
}

/** The text of a corner count. */
const badgeText = (count: number): string => (count > 99 ? '99+' : String(count))

const TONE: Record<NonNullable<IconButtonProps['tone']>, string> = {
  neutral: 'text-fg-muted hover:bg-surface-muted hover:text-fg',
  danger: 'text-danger-600 hover:bg-danger-50 dark:text-danger-400 dark:hover:bg-danger-700/20',
  primary: 'text-primary-600 hover:bg-primary-50 dark:text-primary-300 dark:hover:bg-primary-950',
  success: 'text-success-700 hover:bg-success-50 dark:text-success-400 dark:hover:bg-success-700/20',
  warning: 'text-warning-700 hover:bg-warning-50 dark:text-warning-400 dark:hover:bg-warning-700/20',
  info: 'text-info-600 hover:bg-info-50 dark:text-info-400 dark:hover:bg-info-700/20',
}

/** Square sizes: 24, 28, 36 and 40 px. */
const SIZE: Record<NonNullable<IconButtonProps['size']>, string> = {
  xs: 'size-6',
  sm: 'size-7',
  md: 'size-9',
  lg: 'size-10',
}

export function IconButton({ label, tip, icon, size = 'md', tone = 'neutral', badge, outlined = false, tooltipSide, className, type = 'button', ref, ...rest }: IconButtonProps) {
  return (
    <Tooltip content={tip ?? label} side={tooltipSide}>
      <button
        ref={ref}
        type={type}
        aria-label={label}
        className={cn('relative inline-flex shrink-0 items-center justify-center rounded-lg transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/80 focus-visible:ring-offset-2 focus-visible:ring-offset-page disabled:pointer-events-none disabled:opacity-50', SIZE[size], TONE[tone], outlined && 'border border-current/40 bg-current/10', className)}
        {...rest}
      >
        {icon}
        {badge !== undefined && badge > 0 && (
          <span className="absolute -right-0.5 -top-0.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-danger-600 px-1 text-[10px] font-semibold leading-none text-white" aria-hidden>{badgeText(badge)}</span>
        )}
      </button>
    </Tooltip>
  )
}
