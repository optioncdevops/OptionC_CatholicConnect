import { useId, type ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** The surface of a card: white, or an extremely subtle lavender wash for the one editorial card (the Bishop's Message). */
export type CardTone = 'default' | 'subtle'

const TONE: Record<CardTone, string> = {
  default: 'bg-surface',
  subtle: 'bg-primary-50/40 dark:bg-surface',
}

/** How the title row is drawn: `plain` (default) keeps the title in the card's padding; `band` gives it its own header area (a quiet neutral surface and a thin bottom divider) above a separately padded content area; `line` is the same on the card's own white surface, with the icon in the brand colour and no tile (the prayer cards of the Prayer page). */
export type CardHeader = 'plain' | 'band' | 'line'

export interface CardProps {
  /** Id of the card (`crdDashboardClergy`). */
  id?: string
  title: string
  /** A supporting line under the title (13 px, muted): a date or a progress sentence. */
  description?: string
  /** A monochrome icon on a small neutral tile before the title (the three Diocese Life cards). */
  icon?: ReactNode
  /** Something before the title, such as a progress ring (the setup card). */
  leading?: ReactNode
  /** Right side of the title row: a link, a count or buttons. */
  actions?: ReactNode
  tone?: CardTone
  /** Less padding, for a card that is one short row (the collapsed setup card). */
  compact?: boolean
  /** The header treatment; opt-in, `plain` when omitted so existing cards are unchanged. */
  header?: CardHeader
  /** Links under the content behind a hairline, split from one another by thin vertical rules. */
  footer?: ReactNode
  /** Caps the content at a fixed height and scrolls it vertically when it is longer; the title row and the footer stay in place. */
  scrollable?: boolean
  children?: ReactNode
}

/**
 * One dashboard card: white, a 12 px radius, a clear neutral border and an extremely soft two-layer shadow that lifts it off the grey page; no coloured edge, pattern or
 * icon chip in colour. The title row (mark, title, supporting line, actions), the content and the footer are the same in every card, and the content grows so a footer
 * always sits at the bottom of a stretched card.
 */
export function Card({ id, title, description, icon, leading, actions, tone = 'default', compact, header = 'plain', footer, scrollable, children }: CardProps) {
  const headingId = useId()
  const line = header === 'line'
  const band = header === 'band' || line
  return (
    <section
      id={id}
      aria-labelledby={headingId}
      className={cn('flex min-w-0 flex-col rounded-xl border border-line-strong/60 shadow-[0_1px_2px_rgb(16_24_40/0.05),0_6px_16px_-10px_rgb(16_24_40/0.10)] dark:border-line', band ? 'overflow-hidden' : compact ? 'px-5 py-3.5' : 'p-5', TONE[tone])}
    >
      <div className={cn('flex flex-wrap items-center justify-between gap-x-4 gap-y-2', line ? 'border-b border-line px-[1.125rem] py-3.5' : band ? 'border-b border-primary-100 bg-primary-50 px-4 py-2.5 dark:border-line dark:bg-primary-500/15' : children ? (compact ? 'mb-3' : 'mb-4') : '')}>
        <div className="flex min-w-0 items-center gap-3">
          {leading}
          {icon ? <span className={cn('flex shrink-0 items-center justify-center text-base', line ? 'text-primary-700 dark:text-primary-300' : 'size-8 rounded-lg bg-surface-muted text-fg-muted')} aria-hidden>{icon}</span> : null}
          <div className="min-w-0">
            <h2 id={headingId} className="font-sans text-[1.0625rem] leading-6 font-semibold! text-fg">{title}</h2>
            {description ? <p className="text-[0.8125rem] leading-5 text-fg-muted">{description}</p> : null}
          </div>
        </div>
        {actions ? <div className="flex shrink-0 flex-wrap items-center gap-2">{actions}</div> : null}
      </div>
      {children ? <div className={cn('flex-1', line ? 'p-[1.125rem]' : band && 'p-4', scrollable && 'max-h-64 overflow-y-auto pr-1')}>{children}</div> : null}
      {footer ? <div className="mt-4 flex flex-wrap items-center gap-x-5 gap-y-1 border-t border-line pt-3 sm:gap-x-0 sm:[&>a]:px-4 sm:[&>a+a]:border-l sm:[&>a+a]:border-line sm:[&>a:first-child]:pl-0">{footer}</div> : null}
    </section>
  )
}