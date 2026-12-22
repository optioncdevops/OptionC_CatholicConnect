import type { ReactNode } from 'react'
import { MetricCell, type MetricFact } from './MetricBar'

export interface StatCardProps {
  label: string
  value: string
  icon?: ReactNode
  /** Change versus the previous period, in percent. */
  trend?: number
  hint?: string
  /** Route of the module behind the figure; the card becomes a link to it. */
  to?: string
  /** Id of the link (`lnkStatParishes`); required with `to`. */
  id?: string
  /** The figure is zero or unknown: it is drawn in the quiet text colour so a real figure stands out. */
  muted?: boolean
  /** Colour of the icon tile. */
  tone?: 'primary' | 'info' | 'warning' | 'danger'
  /** More figures of the same card under the main one (`Overall` and its amount), each a label and its value on one line. */
  facts?: readonly StatFact[]
}

/** One more figure of a `StatCard`: a label and its formatted value. */
export type StatFact = MetricFact

/** One figure of a page, drawn as a metric of the shared `MetricBar`; put several in a `MetricBar`. With `to` the metric is a link. */
export function StatCard({ label, value, icon, trend, hint, to, id, muted, tone, facts }: StatCardProps) {
  return <MetricCell label={label} value={value} icon={icon} trend={trend} hint={hint} to={to} id={id} muted={muted} tone={tone} facts={facts} />
}
