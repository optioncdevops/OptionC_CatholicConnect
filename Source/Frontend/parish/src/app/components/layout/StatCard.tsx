import type { ReactNode } from 'react'
import { MetricCell } from './MetricBar'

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
  /** False hides the chevron of a linked card (the hover still shows it is a link). */
  chevron?: boolean
}

/** One figure of a page, drawn as a metric of the shared `MetricBar`; put several in a `MetricBar`. With `to` the metric is a link. */
export function StatCard({ label, value, icon, trend, hint, to, id, muted, tone }: StatCardProps) {
  return <MetricCell label={label} value={value} icon={icon} trend={trend} hint={hint} to={to} id={id} muted={muted} tone={tone} />
}
