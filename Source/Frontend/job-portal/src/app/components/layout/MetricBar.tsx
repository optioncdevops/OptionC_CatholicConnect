import { Children, createContext, Fragment, isValidElement, useContext, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { ChevronRight, TrendingDown, TrendingUp } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { Show } from './primitives'

/** The meaning of a metric; it colours the icon tile only. */
export type MetricTone = 'primary' | 'secondary' | 'info' | 'success' | 'warning' | 'danger'

/** One more figure of a metric: a label and its formatted value. */
export interface MetricFact {
  label: string
  value: string
}

export interface MetricCellProps {
  /** Id of the metric, or of its link or button when it has one. */
  id?: string
  label: string
  /** The figure as text: a count, an amount or a percentage, already formatted. */
  value: string
  icon?: ReactNode
  /** A short line under the label. */
  hint?: string
  /** More figures under the main one, each a label and its value on one line. */
  facts?: readonly MetricFact[]
  /** Hover text of the label. */
  description?: string
  /** Change versus the previous period, in percent; only when the data has it. */
  trend?: number
  /** The figure is zero or unknown: it is drawn quiet. */
  muted?: boolean
  tone?: MetricTone
  /** Route behind the figure: the whole metric is a link. */
  to?: string
  /** What the metric does when selected: the whole metric is a button. */
  onSelect?: () => void
  /** The metric whose view is open. */
  selected?: boolean
  /** The links and buttons of the metric; not used together with `to` or `onSelect`. */
  actions?: ReactNode
}

const BarContext = createContext(false)

/** The metrics a bar really draws: a `Show` or a fragment is opened, so a hidden metric leaves no hole. */
function metricsOf(children: ReactNode): ReactNode[] {
  return Children.toArray(children).flatMap((child) => {
    if (isValidElement<{ when?: unknown; fallback?: ReactNode; children?: ReactNode }>(child)) {
      if (child.type === Show) return metricsOf(child.props.when ? child.props.children : child.props.fallback)
      if (child.type === Fragment) return metricsOf(child.props.children)
    }
    return [child]
  })
}

const TILE: Record<MetricTone, string> = {
  primary: 'bg-primary-50 text-primary-700 dark:bg-primary-500/15 dark:text-primary-300',
  secondary: 'bg-secondary-50 text-secondary-700 dark:bg-secondary-700/15 dark:text-secondary-500',
  info: 'bg-info-50 text-info-700 dark:bg-info-500/15 dark:text-info-400',
  success: 'bg-success-50 text-success-700 dark:bg-success-500/15 dark:text-success-400',
  warning: 'bg-warning-50 text-warning-700 dark:bg-warning-500/15 dark:text-warning-400',
  danger: 'bg-danger-50 text-danger-700 dark:bg-danger-500/15 dark:text-danger-400',
}

/** Columns by the number of metrics, chosen from the width of the bar itself (not the screen), so an open or closed sidebar is handled. A row is never left with a hole. */
const COLUMNS: Record<number, string> = {
  1: 'grid grid-cols-1',
  2: 'grid grid-cols-1 @xs:grid-cols-2',
  3: 'grid grid-cols-1 @lg:grid-cols-3',
  4: 'grid grid-cols-1 @xs:grid-cols-2 @3xl:grid-cols-4',
  5: 'grid grid-cols-1 @xs:grid-cols-2 @4xl:grid-cols-5 @xs:[&>*:last-child]:col-span-2 @4xl:[&>*:last-child]:col-span-1',
  6: 'grid grid-cols-1 @xs:grid-cols-2 @2xl:grid-cols-3 @5xl:grid-cols-6',
  7: 'grid grid-cols-1 @xs:grid-cols-2 @3xl:grid-cols-4 @xs:[&>*:last-child]:col-span-2',
  8: 'grid grid-cols-1 @xs:grid-cols-2 @3xl:grid-cols-4',
}

const FRAME = 'overflow-hidden rounded-xl border border-line shadow-card'

/**
 * The metrics of a page as ONE container with thin separators, instead of a card per figure. It takes any number of metric cards (`StatCard`, `KpiCard`, `MetricCard`) and
 * shares its width equally between them; they all have the same height.
 */
export function MetricBar({ id, children }: { id?: string; children: ReactNode }) {
  const metrics = metricsOf(children)
  const count = metrics.length
  if (count === 0) return null
  return (
    <div id={id} className="@container w-full">
      <div className={cn(FRAME, 'gap-px bg-line', COLUMNS[count] ?? 'flex flex-wrap [&>*]:flex-1 [&>*]:basis-44')}>
        <BarContext.Provider value>{metrics}</BarContext.Provider>
      </div>
    </div>
  )
}

/** One metric: an optional icon tile, then the figure, its label and an optional line. The figure comes first, so the figures of a row line up whatever the length of the labels. */
export function MetricCell({ id, label, value, icon, hint, description, trend, facts, muted, tone = 'primary', to, onSelect, selected, actions }: MetricCellProps) {
  const inBar = useContext(BarContext)
  const up = (trend ?? 0) >= 0
  const body = (
    <>
      {icon ? <span className={cn(inBar ? 'hidden @sm:flex' : 'flex', 'size-9 shrink-0 items-center justify-center rounded-lg text-base', muted ? 'bg-surface-muted text-fg-subtle' : TILE[tone])} aria-hidden>{icon}</span> : null}
      <span className="@container flex min-w-0 flex-1 flex-col">
        <span className={cn('font-sans text-xl leading-8 font-semibold tracking-tight tabular-nums @[9rem]:text-2xl [overflow-wrap:anywhere]', muted ? 'text-fg-subtle' : 'text-fg')}>{value}</span>
        <span className="text-sm leading-5 text-fg-muted" title={description}>{label}</span>
        {trend !== undefined || hint ? (
          <span className="mt-0.5 flex flex-wrap items-center gap-x-2 text-xs text-fg-muted">
            {trend !== undefined && (
              <span className={cn('inline-flex items-center gap-1 font-semibold', up ? 'text-success-700 dark:text-success-400' : 'text-danger-700 dark:text-danger-400')}>
                {up ? <TrendingUp className="size-3.5" aria-hidden /> : <TrendingDown className="size-3.5" aria-hidden />}
                {up ? '+' : '-'}{Math.abs(trend)}%
              </span>
            )}
            {hint}
          </span>
        ) : null}
        {facts && facts.length > 0 ? (
          <span className="mt-1 flex flex-col gap-0.5 text-xs">
            {facts.map((fact) => (
              <span key={fact.label} className="flex gap-1.5">
                <span className="text-fg-muted">{fact.label}</span>
                <span className="font-semibold text-fg tabular-nums">{fact.value}</span>
              </span>
            ))}
          </span>
        ) : null}
        {actions ? <span className="mt-auto flex flex-wrap items-center justify-between gap-2 pt-2">{actions}</span> : null}
      </span>
      {to ? <ChevronRight className="size-4 shrink-0 self-center text-fg-subtle" aria-hidden /> : null}
    </>
  )
  const cell = cn(
    'flex min-w-0 items-start gap-3 px-4 py-3.5 text-left',
    selected ? 'bg-primary-50 dark:bg-primary-500/10' : 'bg-surface dark:bg-surface-raised',
    !inBar && FRAME,
  )
  const interactive = 'transition-colors hover:bg-primary-50/60 focus-visible:ring-2 focus-visible:ring-primary-500/60 focus-visible:outline-none focus-visible:ring-inset motion-reduce:transition-none dark:hover:bg-primary-500/10'
  if (to) return <Link id={id} to={to} className={cn(cell, interactive)}>{body}</Link>
  if (onSelect) return <button id={id} type="button" onClick={onSelect} aria-pressed={selected} className={cn(cell, interactive, 'w-full')}>{body}</button>
  return <div id={id} className={cell}>{body}</div>
}
