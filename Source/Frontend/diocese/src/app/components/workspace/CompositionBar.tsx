import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ArrowRight } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export interface CompositionItem {
  name: string
  value: number
  /** Share of the total in whole percent (computed by the caller from real counts). */
  percent: number
  /** Id of the link (`lnkStatPastors`); required with `to`. */
  id?: string
  /** Route of the module behind the figure: the tile becomes a link. */
  to?: string
  icon?: ReactNode
}

export interface CompositionBarProps {
  id?: string
  /** Accessible name ("Clergy And Religious Composition"). */
  label: string
  items: CompositionItem[]
}

const COLORS = ['var(--chart-1)', 'var(--chart-2)', 'var(--chart-3)', 'var(--chart-4)', 'var(--chart-5)']

/**
 * A breakdown in two parts: one slim proportional bar for the whole, then one tile per category (2 x 2, 4 across on a wide panel). Each tile has a colour-matched icon
 * chip, the name, the count, its share as a percent and its own progress bar; a tile with a page is a link with an arrow. The tiles share the height the panel is given.
 */
export function CompositionBar({ id, label, items }: CompositionBarProps) {
  const total = items.reduce((sum, item) => sum + item.value, 0)
  return (
    <div id={id} className="flex flex-1 flex-col gap-5">
      <div role="img" aria-label={`${label}: ${items.map((item) => `${item.name} ${String(item.value)}`).join(', ')}`} className="flex h-2.5 w-full gap-0.5 overflow-hidden rounded-full bg-surface-muted">
        {items.map((item, index) => (item.value > 0 && total > 0 ? <span key={item.name} className="h-full rounded-full" style={{ width: `${String(item.percent)}%`, background: COLORS[index % COLORS.length] }} /> : null))}
      </div>
      <ul className="grid flex-1 auto-rows-fr grid-cols-1 gap-3 sm:grid-cols-2 2xl:grid-cols-4">
        {items.map((item, index) => {
          const color = COLORS[index % COLORS.length]
          const body = (
            <>
              <span className="flex items-center justify-between gap-2">
                <span className="flex min-w-0 items-center gap-2.5">
                  <span className="flex size-9 shrink-0 items-center justify-center rounded-xl" style={{ color, background: `color-mix(in srgb, ${color} 14%, transparent)` }} aria-hidden>{item.icon}</span>
                  <span className="truncate text-sm font-semibold text-fg-muted">{item.name}</span>
                </span>
                {item.to && <ArrowRight className="size-4 shrink-0 text-fg-subtle transition group-hover:translate-x-0.5 group-hover:text-fg" aria-hidden />}
              </span>
              <span className="mt-3 flex items-baseline justify-between gap-2">
                <span className={cn('text-3xl leading-9 font-bold tracking-tight tabular-nums', item.value === 0 ? 'text-fg-subtle' : 'text-fg')}>{item.value}</span>
                <span className="text-sm font-semibold tabular-nums text-fg-muted">{`${String(item.percent)}%`}</span>
              </span>
              <span className="mt-2 block h-1.5 w-full overflow-hidden rounded-full bg-surface-muted" aria-hidden>
                <span className="block h-full rounded-full" style={{ width: `${String(item.percent)}%`, background: color }} />
              </span>
            </>
          )
          const tile = 'group flex h-full flex-col justify-center rounded-xl border border-line/70 bg-surface-muted/40 p-4 transition motion-reduce:transition-none'
          return (
            <li key={item.name}>
              {item.to ? <Link id={item.id} to={item.to} className={cn(tile, 'hover:border-primary-200 hover:bg-surface hover:shadow-card')}>{body}</Link> : <div className={tile}>{body}</div>}
            </li>
          )
        })}
      </ul>
    </div>
  )
}
