import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'
import type { ButtonSize } from './Button'

export interface ButtonNavbarItem<K extends string = string> {
  key: K
  /** Id of the button (`btnCfrSyncKindDiocese`). Left out, the button has no id. */
  id?: string
  label: ReactNode
  /** A small icon before the label: muted when idle, in the brand colour when chosen. */
  icon?: ReactNode
  disabled?: boolean
}

export interface ButtonNavbarProps<K extends string> {
  /** Id of the strip (`navCfrSyncKind`). */
  id?: string
  /** Names the group for a screen reader ("Choose View"). */
  ariaLabel: string
  items: ButtonNavbarItem<K>[]
  value: K
  onChange: (key: K) => void
  size?: ButtonSize
  /** Tighter segments (less padding and gap), so a long strip such as the eight tabs of an event fits one row on a desktop screen. */
  dense?: boolean
  className?: string
}

/** Height, padding and text size of one segment by size (`sm` is the default of the old button row). */
const SIZE_CLASS: Record<ButtonSize, string> = {
  xs: 'h-7 gap-1.5 px-2.5 text-xs',
  sm: 'h-9 gap-2 px-3.5 text-sm',
  md: 'h-10 gap-2 px-4 text-sm',
  lg: 'h-11 gap-2.5 px-5 text-base',
}

/** The segment that is chosen: a raised white pill, brand-colour text and icon, and a short gold bar under the label (the accent of the app). */
const ACTIVE_CLASS = 'bg-surface text-primary-700 shadow-[0_1px_2px_rgb(16_24_40/0.10),0_0_0_1px_rgb(16_24_40/0.05)] after:absolute after:inset-x-4 after:bottom-0.5 after:h-0.5 after:rounded-full after:bg-warning-400 dark:bg-surface-raised dark:text-primary-200 dark:shadow-[0_0_0_1px_rgb(255_255_255/0.08)]'

/** A segment that is not chosen: quiet text that gains a soft tint on hover. */
const IDLE_CLASS = 'text-fg-muted hover:bg-surface/60 hover:text-fg active:bg-surface/80 dark:hover:bg-surface-raised/60'

/**
 * A strip that switches one view or section of a page (Diocese / Parish, Calendar / Grid): a soft rounded track holding one segment per view, the
 * chosen segment a raised white pill with a brand-colour label and a gold underline accent, the others quiet text. The icon sits before the label. The segments wrap onto more lines inside the track when the width runs out, so every segment is always visible and reachable (nothing
 * scrolls out of sight); the theme and dark mode follow. It is a group of toggle buttons (`aria-pressed`), so Tab moves between the segments and Enter or Space chooses one.
 */
export function ButtonNavbar<K extends string>({ id, ariaLabel, items, value, onChange, size, dense, className }: ButtonNavbarProps<K>) {
  return (
    <div className={cn('max-w-full', className)}>
      <div
        id={id}
        role="group"
        aria-label={ariaLabel}
        className="inline-flex max-w-full flex-wrap items-center gap-1 rounded-2xl border border-line/70 bg-line-strong/25 p-1 dark:bg-surface-muted"
      >
        {items.map((item) => {
          const active = item.key === value
          return (
            <button
              key={item.key}
              id={item.id}
              type="button"
              aria-pressed={active}
              disabled={item.disabled}
              onClick={() => { onChange(item.key) }}
              className={cn(
                'relative inline-flex shrink-0 items-center justify-center rounded-lg font-semibold whitespace-nowrap transition-[background-color,color,box-shadow] duration-150 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/80 disabled:cursor-not-allowed disabled:opacity-50 motion-reduce:transition-none',
                dense ? 'h-9 gap-1.5 px-2.5 text-sm' : SIZE_CLASS[size ?? 'sm'],
                active ? ACTIVE_CLASS : IDLE_CLASS,
              )}
            >
              {item.icon ? <span className={cn('inline-flex [&_svg]:size-4', active ? 'text-primary-600 dark:text-primary-300' : 'text-fg-subtle')} aria-hidden>{item.icon}</span> : null}
              {item.label}
            </button>
          )
        })}
      </div>
    </div>
  )
}
