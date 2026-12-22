import type { ReactNode } from 'react'
import { MetricCell } from '../layout/MetricBar'

export interface MetricCardProps {
  /** Id of the metric (`crdParish360Families`). */
  id?: string
  label: string
  /** The figure as text (thousands separators already applied). */
  value: string
  /** The figure is zero: drawn quiet. */
  zero?: boolean
  /** An outline icon on a soft theme tile, centred above the figure. */
  icon: ReactNode
  /** A muted line under the label (what the figure counts). */
  hint?: string
  /** The link at the bottom (View All); none when the menu does not show the page. */
  action?: ReactNode
}

/** One figure of a bento card with its link, drawn as a metric of the shared `MetricBar`; put several in a `MetricBar`. */
export function MetricCard({ id, label, value, zero, icon, hint, action }: MetricCardProps) {
  return <MetricCell id={id} label={label} value={value} muted={zero} icon={icon} hint={hint} actions={action} />
}
