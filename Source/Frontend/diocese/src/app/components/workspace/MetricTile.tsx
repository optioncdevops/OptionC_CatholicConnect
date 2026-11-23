import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ArrowUpRight, Plus } from '@app/components/icons/fontAwesome'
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
  /** Colour of the icon chip and of the soft glow in the corner of the cell. */
  accent: MetricAccent
  /** Route of the module behind the figure: the label and the figure become a link. */
  to?: string
  /** A small "+ Add" link under the figure. */
  action?: MetricTileAction
}

const ICON: Record<MetricAccent, string> = {
  purple: 'bg-gradient-to-br from-primary-500 to-primary-700 text-white',
  gold: 'bg-gradient-to-br from-gold-400 to-gold-600 text-white',
  blue: 'bg-gradient-to-br from-info-500 to-info-700 text-white',
  green: 'bg-gradient-to-br from-success-500 to-success-700 text-white',
}
const GLOW: Record<MetricAccent, string> = {
  purple: 'bg-primary-500',
  gold: 'bg-gold-400',
  blue: 'bg-info-500',
  green: 'bg-success-500',
}

/** One cell of the headline band: a soft accent glow in the corner, the label beside a gradient icon chip, the figure very large, and a quiet "View All" or "+ Add" link. The label and figure are one link when the figure has a page. */
export function MetricTile({ id, label, value, icon, accent, to, action }: MetricTileProps) {
  const body = (
    <>
      <span className="flex items-center justify-between gap-2">
        <span className="text-sm font-medium text-fg-muted">{label}</span>
        <span className={cn('flex size-9 items-center justify-center rounded-xl shadow-sm', ICON[accent])}>{icon}</span>
      </span>
      <span className="mt-3 block text-5xl leading-[3.25rem] font-semibold tracking-tight tabular-nums text-fg">{value}</span>
    </>
  )
  return (
    <div className="relative isolate flex min-w-0 flex-col justify-between gap-4 overflow-hidden border-line/70 p-5 even:border-l xl:border-l xl:first:border-l-0 [&:nth-child(n+3)]:border-t xl:[&:nth-child(n+3)]:border-t-0 sm:p-6">
      <span className={cn('pointer-events-none absolute -top-10 -right-10 -z-10 size-32 rounded-full opacity-[0.08] blur-2xl', GLOW[accent])} aria-hidden />
      {to ? <Link id={id} to={to} className="block rounded-md">{body}</Link> : <div>{body}</div>}
      {action ? (
        <Link id={action.id} to={action.to} className="inline-flex min-h-8 w-fit items-center gap-1 rounded-md text-sm font-semibold text-primary-700 hover:underline dark:text-primary-300">
          <Plus className="size-4" aria-hidden />
          {action.label}
        </Link>
      ) : to ? (
        <span className="inline-flex items-center gap-1 text-sm font-medium text-fg-subtle" aria-hidden>View All<ArrowUpRight className="size-4" /></span>
      ) : null}
    </div>
  )
}

export interface MetricGridProps {
  children?: ReactNode
}

/** The headline band: four cells on one rounded surface split by hairlines (two per row below 1280 px). */
export function MetricGrid({ children }: MetricGridProps) {
  return <div className="grid grid-cols-2 overflow-hidden rounded-2xl border border-line/70 bg-surface shadow-[0_1px_2px_rgb(16_24_40/0.04),0_16px_32px_-20px_rgb(16_24_40/0.14)] xl:grid-cols-4 dark:bg-surface-raised">{children}</div>
}
