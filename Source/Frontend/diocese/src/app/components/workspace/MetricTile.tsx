import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ArrowRight, Plus } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export type MetricAccent = 'purple' | 'gold' | 'blue' | 'green'

export interface MetricTileAction {
  /** Id of the action link (`lnkAddVicariate`). */
  id: string
  label: string
  to: string
}

export interface MetricTileProps {
  /** Id of the tile link (`lnkStatParishes`); required with `to`. */
  id?: string
  label: string
  value: string
  icon: ReactNode
  /** Colour of the icon chip, the corner wash, the watermark and the pill link. */
  accent: MetricAccent
  /** Route of the module behind the figure: the label and the figure become a link. */
  to?: string
  /** A small "+ Add" pill link (replaces "View All"). */
  action?: MetricTileAction
}

const CHIP: Record<MetricAccent, string> = {
  purple: 'bg-gradient-to-br from-primary-500 to-primary-700 text-white',
  gold: 'bg-gradient-to-br from-gold-400 to-gold-600 text-white',
  blue: 'bg-gradient-to-br from-info-500 to-info-700 text-white',
  green: 'bg-gradient-to-br from-success-500 to-success-700 text-white',
}
const WASH: Record<MetricAccent, string> = {
  purple: 'from-primary-600/20 via-primary-600/[0.05]',
  gold: 'from-gold-500/25 via-gold-500/[0.06]',
  blue: 'from-info-600/20 via-info-600/[0.05]',
  green: 'from-success-600/20 via-success-600/[0.05]',
}
const MARK: Record<MetricAccent, string> = {
  purple: 'text-primary-600',
  gold: 'text-gold-500',
  blue: 'text-info-600',
  green: 'text-success-600',
}
const LINK: Record<MetricAccent, string> = {
  purple: 'text-primary-700 dark:text-primary-300',
  gold: 'text-gold-700 dark:text-gold-400',
  blue: 'text-info-700 dark:text-info-400',
  green: 'text-success-700 dark:text-success-400',
}

const PILL = 'absolute right-4 bottom-4 inline-flex min-h-8 w-fit items-center gap-1.5 rounded-full border border-line/70 bg-surface/80 px-3 text-sm font-semibold shadow-sm backdrop-blur-sm transition group-hover:gap-2.5'

/**
 * One headline card: a soft accent wash from the top-left corner, a gradient icon chip beside the label, the figure large with the same icon as a faint oversized
 * watermark behind it, and a compact pill link ("View All" or "+ Add") on the card instead of a separate footer. The label and figure are one link when the
 * figure has a page. The card lifts slightly on hover.
 */
export function MetricTile({ id, label, value, icon, accent, to, action }: MetricTileProps) {
  const body = (
    <>
      <span className="flex items-center gap-2.5">
        <span className={cn('flex size-9 shrink-0 items-center justify-center rounded-xl shadow-sm', CHIP[accent])}>{icon}</span>
        <span className="text-sm font-semibold text-fg-muted">{label}</span>
      </span>
      <span className="mt-3 block text-5xl leading-[3.25rem] font-bold tracking-tight tabular-nums text-fg">{value}</span>
    </>
  )
  return (
    <div className={cn('group relative isolate flex min-w-0 flex-col overflow-hidden rounded-2xl border border-line/70 bg-gradient-to-br to-transparent bg-surface p-4 shadow-card transition duration-200 hover:-translate-y-0.5 hover:shadow-lg motion-reduce:transition-none motion-reduce:hover:translate-y-0 dark:bg-surface-raised', WASH[accent])}>
      <span className={cn('pointer-events-none absolute -top-3 -right-2 -z-10 opacity-[0.14] transition duration-300 group-hover:scale-110 group-hover:opacity-[0.22] [&_svg]:size-32', MARK[accent])} aria-hidden>{icon}</span>
      {to ? <Link id={id} to={to} className="block rounded-md">{body}</Link> : <div>{body}</div>}
      {action ? (
        <Link id={action.id} to={action.to} className={cn(PILL, LINK[accent], 'hover:bg-surface')}>
          <Plus className="size-4" aria-hidden />
          {action.label}
        </Link>
      ) : to ? (
        <span className={cn(PILL, LINK[accent])} aria-hidden>
          View All
          <ArrowRight className="size-4" />
        </span>
      ) : null}
    </div>
  )
}

export interface MetricGridProps {
  children?: ReactNode
}

/** The headline row: four separate cards (two per row below 1280 px, one on a phone). */
export function MetricGrid({ children }: MetricGridProps) {
  return <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">{children}</div>
}
