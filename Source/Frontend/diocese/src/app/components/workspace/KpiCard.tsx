import type { ReactNode } from 'react'
import { MetricCell } from '../layout/MetricBar'

export interface KpiCardProps {
  /** Id of the card (`crdDashboardParishes`). */
  id?: string
  label: string
  /** What the figure counts, as the hover text of the label; omit when the label is self-explanatory. */
  description?: string
  /** The figure as text (thousands separators already applied). */
  value: string
  /** The figure is zero: it is drawn quiet, without any extra emphasis. */
  zero?: boolean
  /** One outline icon, drawn in neutral grey on a neutral tile of the same size in every card. */
  icon: ReactNode
  /** The links and buttons at the bottom, always in the same places (View All left, Add right). Left out, the card has no action row and no hairline. */
  actions?: ReactNode
  /** A soft colour for the card (a light tinted background, border and icon tile); without it the card keeps the neutral surface. Give each card of a row the tone that matches what it counts. */
  tone?: KpiTone
}

export type KpiTone = 'primary' | 'secondary' | 'info' | 'success' | 'warning' | 'danger'

/** One count, drawn as a metric of the shared `MetricBar`; put several in a `MetricBar`. */
export function KpiCard({ id, label, description, value, zero, icon, actions, tone }: KpiCardProps) {
  return <MetricCell id={id} label={label} description={description} value={value} muted={zero} icon={icon} actions={actions} tone={tone} />
}
