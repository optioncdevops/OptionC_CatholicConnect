import { useId, type ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

export interface PortalCardProps {
  /** Id of the card (`cardDashboardToday`). */
  id?: string
  /** The card heading, shown in the header; omit it for a card that has no header (its content stands alone). */
  title?: string
  /** A leading icon of the header, drawn on a soft tile. */
  icon?: ReactNode
  /** A short supporting line under the title (the liturgical day, a date). */
  description?: string
  /** The right end of the header: one text link or a small control. */
  actions?: ReactNode
  /** The body surface: `plain` is the white surface, `soft` a very light theme tint (a devotional card). */
  tone?: 'plain' | 'soft'
  /** The body scrolls inside the card (keyboard reachable) when the content is taller than the card allows: a fixed height from the layout (see `QuadGrid` `clipBottomRight`), else a maximum of 28 rem. */
  scroll?: boolean
  children?: ReactNode
}

/**
 * The one container of a portal page: a 16 px radius, one subtle border and the surface colour. The header is a soft theme-tinted strip (an icon tile, the title and an optional supporting line, one action at the right) with a hairline under
 * it, so the title reads as the card's identity and the body as its content; there is no further box inside. The body holds one or more children, each padded and set apart by a single hairline; a `PortalSection` child draws its own heading.
 * Without a title the card has no header.
 */
export function PortalCard({ id, title, icon, description, actions, tone = 'plain', scroll, children }: PortalCardProps) {
  const headingId = useId()
  return (
    <section id={id} aria-labelledby={title ? headingId : undefined} className="flex min-w-0 flex-auto flex-col overflow-hidden rounded-2xl border border-line bg-surface shadow-[0_1px_2px_rgb(16_24_40/0.04)]">
      {title ? (
        <header className="flex items-center justify-between gap-3 border-b border-primary-100 bg-primary-50/70 px-4 py-1.5 dark:border-line dark:bg-primary-500/10">
          <div className="flex min-w-0 items-center gap-2.5">
            {icon ? <span className="flex size-7 shrink-0 items-center justify-center rounded-lg bg-surface text-base text-primary-600 ring-1 ring-primary-100 dark:bg-surface-raised dark:text-primary-300 dark:ring-line" aria-hidden>{icon}</span> : null}
            <div className="min-w-0">
              <h3 id={headingId} className="font-sans text-base leading-6 font-semibold! tracking-tight text-fg">{title}</h3>
              {description ? <p className="text-sm leading-5 text-fg-muted">{description}</p> : null}
            </div>
          </div>
          {actions ? <div className="flex shrink-0 items-center gap-2">{actions}</div> : null}
        </header>
      ) : null}
      <div
        {...(scroll ? { tabIndex: 0, role: 'region', 'aria-label': title ?? 'Content' } : {})}
        className={cn('flex min-w-0 flex-col divide-y divide-line [&>*]:px-5 [&>*]:py-3', tone === 'soft' ? 'bg-primary-50/30 dark:bg-surface-raised' : '', scroll ? 'max-h-[28rem] min-h-0 flex-1 overflow-y-auto overscroll-contain [scrollbar-width:thin] [scrollbar-color:var(--color-fg-subtle)_transparent] focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-primary-500 lg:max-h-none' : '')}
      >{children}</div>
    </section>
  )
}
