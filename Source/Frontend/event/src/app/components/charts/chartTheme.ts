import { useSyncExternalStore } from 'react'

/**
 * The one place that styles every chart: colours come from the `--chart-*` theme tokens (they switch with the light / dark theme and are each at least 3:1 on the card surface), so no
 * chart carries a colour of its own. `SERIES_COLORS` is the order a chart takes for its categories or series: the brand teal in three steps, then a neutral gray.
 */
export const CHART_COLORS = ['var(--chart-1)', 'var(--chart-2)', 'var(--chart-3)', 'var(--chart-4)', 'var(--chart-5)', 'var(--chart-6)']
export const SERIES_COLORS = ['var(--chart-primary)', 'var(--chart-secondary)', 'var(--chart-tertiary)', 'var(--chart-neutral)'] as const

/** The status colours of a chart: a warning (needs attention) and a success. They are used only where the colour means something. */
export const CHART_STATUS = Object.freeze({ attention: 'var(--warning-text)', success: 'var(--success-text)' } as const)

export const axisProps = { tick: { fill: 'var(--fg-muted)', fontSize: 12 }, axisLine: false, tickLine: false } as const
export const gridProps = { vertical: false, stroke: 'var(--grid)', strokeDasharray: '3 3' } as const
export const tooltipStyle = { background: 'var(--surface-raised)', border: '1px solid var(--line)', borderRadius: 8, color: 'var(--fg)', fontSize: 12 } as const

const REDUCED_MOTION = '(prefers-reduced-motion: reduce)'
const subscribeMotion = (notify: () => void) => {
  const query = window.matchMedia(REDUCED_MOTION)
  query.addEventListener('change', notify)
  return () => { query.removeEventListener('change', notify) }
}

/** True when the person asked the system for less motion: the charts then draw at once instead of animating in. */
export const usePrefersReducedMotion = () => useSyncExternalStore(subscribeMotion, () => window.matchMedia(REDUCED_MOTION).matches, () => false)
