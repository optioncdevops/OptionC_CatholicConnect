import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface DevotionCardProps {
  id?: string
  title: string
  /** The status badge at the right of the title. */
  badge?: ReactNode
  /** Actions pinned to the bottom behind a hairline. */
  footer?: ReactNode
  children?: ReactNode
}

/** A white card of a devotion (a novena): bold title with a status badge, the content, and a footer that sits at the bottom of a stretched card. */
export function DevotionCard({ id, title, badge, footer, children }: DevotionCardProps) {
  return (
    <article id={id} className="flex flex-col gap-2.5 rounded-xl border border-line bg-surface p-4 dark:bg-surface-raised">
      <div className="flex items-start gap-2.5">
        <b className="flex-1 text-[1.0625rem] leading-snug text-fg">{title}</b>
        {badge}
      </div>
      {children}
      {footer ? <div className="mt-auto flex flex-wrap items-center gap-2 border-t border-line pt-2.5">{footer}</div> : null}
    </article>
  )
}

/** `past` is a day that has gone by without being prayed (a soft tint); `today` has the gold ring. */
export type DayState = 'open' | 'done' | 'today' | 'past'

export interface DayButtonProps {
  id?: string
  /** The day number. */
  label: string
  state?: DayState
  /** True for a day that is prayed (shown filled). */
  done?: boolean
  disabled?: boolean
  onClick: () => void
}

/** One square of the nine-day grid of a novena: filled when prayed, ringed in gold when it is today. */
export function DayButton({ id, label, state = 'open', done, disabled, onClick }: DayButtonProps) {
  return (
    <button
      id={id}
      type="button"
      aria-pressed={done}
      disabled={disabled}
      onClick={onClick}
      className={cn(
        'aspect-square rounded-md border p-0 text-xs font-bold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:cursor-default disabled:opacity-60',
        done ? 'border-primary-600 bg-primary-600 text-white dark:border-primary-400 dark:bg-primary-400 dark:text-primary-950' : state === 'past' ? 'border-primary-400 bg-primary-200 text-primary-800 dark:border-primary-500 dark:bg-primary-900 dark:text-primary-200' : 'border-line bg-surface text-fg-muted dark:bg-surface-raised',
        state === 'today' && 'ring-2 ring-[#d4a017]',
      )}
    >
      {label}
    </button>
  )
}

/** The nine-column grid of `DayButton`s. */
export function DayGrid({ children }: { children?: ReactNode }) {
  return <div className="grid grid-cols-9 gap-1">{children}</div>
}
