import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ArrowRight } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { cn } from '@app/utilities/cn'

/** The colour family of the icon tile of a figure tile. */
export type FigureTone = 'primary' | 'info' | 'gold'

const TILE: Record<FigureTone, string> = {
  primary: 'bg-primary-100 text-primary-700 dark:bg-primary-900/60 dark:text-primary-200',
  info: 'bg-info-50 text-info-700 dark:bg-info-700/20 dark:text-info-400',
  gold: 'bg-gold-400/20 text-gold-700 dark:bg-gold-500/20 dark:text-gold-400',
}

export interface FigureTileProps {
  /** Id of the tile or of its link (`lnkParish360Families`). */
  id?: string
  label: string
  /** The figure as text (thousands separators already applied). */
  value: string
  /** The figure is zero: it is drawn quiet. */
  zero?: boolean
  icon: ReactNode
  tone?: FigureTone
  /** The page that lists these entries: the whole tile becomes the link and shows "View All"; a plain tile when absent. */
  to?: string
  /** One short line under the figure ("families in this parish"). */
  hint?: string
}

/**
 * One large figure of an overview page: a soft violet wash fading to white, the label above a big tabular figure, the icon on a tinted tile and, when the role may open the list, a View All line that
 * slides its arrow on hover. The tile lifts its shadow and shows a violet ring on keyboard focus; light surface only.
 */
export function FigureTile({ id, label, value, zero, icon, tone = 'primary', to, hint }: FigureTileProps) {
  const surface = 'group relative flex min-w-0 flex-col gap-3 overflow-hidden rounded-xl border border-line bg-gradient-to-br from-primary-50/70 via-surface to-surface p-4 shadow-card dark:from-primary-950/30 dark:bg-surface-raised'
  const body = (
    <>
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <p className="text-sm font-medium text-fg-muted">{label}</p>
          <p className={cn('mt-1 font-sans text-4xl leading-10 font-semibold tracking-tight tabular-nums', zero ? 'text-fg-subtle' : 'text-fg')}>{value}</p>
          {hint ? <p className="mt-1 text-[0.8125rem] text-fg-muted">{hint}</p> : null}
        </div>
        <span className={cn('flex size-12 shrink-0 items-center justify-center rounded-xl text-xl', TILE[tone])} aria-hidden>{icon}</span>
      </div>
      {to ? (
        <span className="inline-flex items-center gap-1.5 border-t border-line pt-2.5 text-sm font-medium text-primary-700 dark:text-primary-300">
          View All
          <Icon as={ArrowRight} size="sm" className="transition-transform group-hover:translate-x-1 motion-reduce:transition-none" />
        </span>
      ) : null}
    </>
  )
  if (to) {
    return (
      <Link id={id} to={to} aria-label={`${label}: ${value}. View all`} className={cn(surface, 'transition-shadow hover:shadow-lg focus-visible:ring-2 focus-visible:ring-primary-500/60 focus-visible:outline-none motion-reduce:transition-none')}>
        {body}
      </Link>
    )
  }
  return <div id={id} className={surface}>{body}</div>
}
