import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { cn } from '@app/utilities/cn'

export interface CompositionItem {
  name: string
  value: number
  /** Share of the total in whole percent (computed by the caller from real counts). */
  percent: number
  /** Id of the link (`lnkStatPastors`); required with `to`. */
  id?: string
  /** Route of the module behind the figure: the legend cell becomes a link. */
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
 * One proportional bar over an open legend, so the counts and their distribution are one figure: the bar splits into one rounded coloured segment per category that
 * has people (an empty track when nobody is recorded) and each legend cell, split from the next by a thin line, carries the colour, the name, the count and the percent.
 */
export function CompositionBar({ id, label, items }: CompositionBarProps) {
  const total = items.reduce((sum, item) => sum + item.value, 0)
  return (
    <div id={id} className="flex flex-col gap-6">
      <div role="img" aria-label={`${label}: ${items.map((item) => `${item.name} ${String(item.value)}`).join(', ')}`} className="flex h-3.5 w-full gap-1 overflow-hidden rounded-full bg-surface-muted">
        {items.map((item, index) => (item.value > 0 && total > 0 ? <span key={item.name} className="h-full rounded-full" style={{ width: `${String(item.percent)}%`, background: COLORS[index % COLORS.length] }} /> : null))}
      </div>
      <ul className="grid grid-cols-2 gap-x-2 gap-y-5 xl:grid-cols-4 xl:gap-x-0 xl:gap-y-0 xl:divide-x xl:divide-line/70">
        {items.map((item, index) => {
          const body = (
            <>
              <span className="flex items-center gap-2 text-sm font-medium text-fg-muted">
                <span className="size-2.5 shrink-0 rounded-full" style={{ background: COLORS[index % COLORS.length] }} aria-hidden />
                {item.name}
              </span>
              <span className="mt-1.5 flex items-baseline gap-2">
                <span className={cn('text-4xl leading-10 font-semibold tracking-tight tabular-nums', item.value === 0 ? 'text-fg-muted' : 'text-fg')}>{item.value}</span>
                <span className="text-sm font-medium tabular-nums text-fg-subtle">{`${String(item.percent)}%`}</span>
              </span>
            </>
          )
          const cell = 'block h-full rounded-lg px-3 py-1 xl:rounded-none xl:px-5'
          return (
            <li key={item.name} className="xl:first:[&>*]:pl-0">
              {item.to ? <Link id={item.id} to={item.to} className={cn(cell, 'transition-colors hover:bg-primary-50/70 motion-reduce:transition-none dark:hover:bg-primary-950/40')}>{body}</Link> : <div className={cell}>{body}</div>}
            </li>
          )
        })}
      </ul>
    </div>
  )
}
