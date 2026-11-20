import { useId, type ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface PanelProps {
  /** Id of the panel (`pnlDashboardClergy`). */
  id?: string
  title: string
  /** A small icon shown on a soft gradient chip before the title. */
  icon?: ReactNode
  /** Right side of the title row: a badge or a small button. */
  actions?: ReactNode
  /** `accent` gives the panel a faint violet wash that fades to white (a step to take, a message). */
  tone?: 'default' | 'accent'
  /** Centre the content vertically in the space the panel is given (an empty state). */
  centered?: boolean
  /** A line pinned to the bottom of the panel (a date and a link), whatever the height of the panel. */
  footer?: ReactNode
  children?: ReactNode
}

/**
 * A premium panel: a 16 px radius, a hairline border and a two-layer soft shadow (a tight one for the edge, a wide faint one for lift), the title with a small gradient icon
 * chip and no divider. It fills the height of its grid cell and its body grows, so two panels side by side end at the same line and no gap is left under the shorter one.
 */
export function Panel({ id, title, icon, actions, tone = 'default', centered, footer, children }: PanelProps) {
  const headingId = useId()
  return (
    <section
      id={id}
      aria-labelledby={headingId}
      className={cn(
        'flex h-full min-w-0 flex-col rounded-2xl border border-line/70 p-6 shadow-[0_1px_2px_rgb(16_24_40/0.04),0_16px_32px_-20px_rgb(16_24_40/0.14)]',
        tone === 'accent' ? 'bg-gradient-to-br from-primary-50/80 via-surface to-surface dark:bg-none dark:bg-surface-raised' : 'bg-surface dark:bg-surface-raised',
      )}
    >
      <div className="mb-5 flex items-center justify-between gap-3">
        <div className="flex min-w-0 items-center gap-3">
          {icon && <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-primary-50 to-primary-100 text-primary-600 ring-1 ring-primary-200/60 dark:from-primary-950 dark:to-primary-900 dark:text-primary-300 dark:ring-primary-800 [&>svg]:size-[1.125rem]" aria-hidden>{icon}</span>}
          <h2 id={headingId} className="font-sans text-lg leading-6 font-semibold tracking-tight text-fg">{title}</h2>
        </div>
        {actions && <div className="flex shrink-0 items-center gap-2">{actions}</div>}
      </div>
      <div className={cn('flex min-h-0 flex-1 flex-col', centered && 'justify-center')}>{children}</div>
      {footer && <div className="mt-5 border-t border-line/70 pt-4">{footer}</div>}
    </section>
  )
}
