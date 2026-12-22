import type { ReactNode } from 'react'
import { MetricBar, MetricCell } from '../layout/MetricBar'

/** The meaning of a figure; only warning and danger colour its card. */
export type FigureTone = 'primary' | 'info' | 'success' | 'warning' | 'danger'

/** One figure of a `FigureBand`. */
export interface FigureBandItem {
  /** Id of the figure (`cardStoreTotalItems`). */
  id: string
  label: string
  /** The figure as text. */
  value: string
  /** A short line under the figure ("3 Payments"). */
  hint?: string
  icon: ReactNode
  tone?: FigureTone
  /** The figure is zero: drawn quiet, without its colour. */
  zero?: boolean
  /** What the figure opens; with it the whole cell is a button. */
  onSelect?: () => void
}

/** The figures of a page given as a list, drawn in the shared `MetricBar`. */
export function FigureBand({ id, items, activeId }: { id: string; items: readonly FigureBandItem[]; /** The figure whose tab is open. */ activeId?: string }) {
  return (
    <MetricBar id={id}>
      {items.map((item) => (
        <MetricCell key={item.id} id={item.id} label={item.label} value={item.value} hint={item.hint} icon={item.icon} tone={item.tone} muted={item.zero} onSelect={item.onSelect} selected={item.onSelect && activeId !== undefined ? item.id === activeId : undefined} />
      ))}
    </MetricBar>
  )
}
