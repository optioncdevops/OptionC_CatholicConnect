import type { ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** One fact under the season text; `tone` draws a small color dot before it. */
export interface SeasonFact {
  id: string
  text: string
  tone?: 'primary' | 'success' | 'neutral'
}

const DOT = { primary: 'bg-primary-500', success: 'bg-success-500', neutral: 'bg-line-strong' }

export interface SeasonPanelProps {
  id?: string
  eyebrow: string
  /** The season (`Advent`). */
  title: string
  /** The week (`Week 3 of Advent`). */
  subtitle?: string
  description?: string
  /** The season visual on the right (the Advent wreath, or a season icon); it sits straight on the tint. */
  visual?: ReactNode
  facts?: readonly SeasonFact[]
  /** The link at the end of the fact row. */
  actions?: ReactNode
  /** A last line (the next Mass). */
  footnote?: ReactNode
}

/**
 * The liturgical season as a compact card on a soft theme tint: the eyebrow with the season under it in a large weight, the week and a short description on the left, the season's visual on the right (directly on the tint, no circle behind
 * it), then one wrapped row of facts and the link and an optional footnote line. No dark fill and no horizontal rules; its height follows its content.
 */
export function SeasonPanel({ id, eyebrow, title, subtitle, description, visual, facts, actions, footnote }: SeasonPanelProps) {
  return (
    <section id={id} aria-label={eyebrow} className="flex min-w-0 flex-col gap-2.5 rounded-2xl border border-primary-100 bg-primary-50/70 px-5 py-4 dark:border-line dark:bg-primary-500/10">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex min-w-0 flex-col gap-0.5">
          <p className="text-sm font-semibold tracking-wide text-primary-700 uppercase dark:text-primary-300">{eyebrow}</p>
          <p className="font-sans text-3xl leading-9 font-bold tracking-tight text-fg">{title}</p>
          {subtitle ? <p className="text-base font-semibold text-fg">{subtitle}</p> : null}
        </div>
        {visual ? <div className="flex max-w-full shrink-0 items-center justify-center text-primary-500 dark:text-primary-300" aria-hidden>{visual}</div> : null}
      </div>
      {description ? <p className="text-base leading-6 text-fg-muted">{description}</p> : null}
      {facts?.length || actions ? (
        <div className="flex flex-wrap items-center gap-x-5 gap-y-1">
          {facts?.map((fact) => (
            <p key={fact.id} id={fact.id} className="flex items-center gap-2 text-sm font-medium text-fg">
              {fact.tone ? <span className={cn('size-2.5 rounded-full', DOT[fact.tone])} aria-hidden /> : null}
              {fact.text}
            </p>
          ))}
          {actions}
        </div>
      ) : null}
      {footnote ? <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-sm">{footnote}</div> : null}
    </section>
  )
}
