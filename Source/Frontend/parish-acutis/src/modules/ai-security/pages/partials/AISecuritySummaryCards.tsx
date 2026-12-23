import { AlertTriangle, ClipboardList, Eye, ShieldCheck } from '@app/components/icons/fontAwesome'
import { StatCard, MetricBar } from '@app/components/layout'
import { Icon, Skeleton } from '@app/components/ui'
import { formatInteger } from '@app/utilities/numberFormat'
import type { AISecuritySummary } from '../../types/AISecurity.types'

export interface AISecuritySummaryCardsProps {
  /** The figures of the date range and portal; `undefined` until the first load. */
  summary: AISecuritySummary | undefined
  loading: boolean
}

/** The four figures above the list: every blocked request of the range, the ones nobody has reviewed yet, and the High and Medium ones. A skeleton stands in until the first load. */
export function AISecuritySummaryCards({ summary, loading }: AISecuritySummaryCardsProps) {
  //#region Render
  if (loading && summary === undefined) return <Skeleton height="lg" />
  return (
    <MetricBar>
      <StatCard id="txtSecurityTotal" label="Total Attempts" value={formatInteger(summary?.total)} icon={<Icon as={ClipboardList} />} muted={!summary?.total} />
      <StatCard id="txtSecurityNew" label="New" value={formatInteger(summary?.unreviewed)} icon={<Icon as={Eye} />} tone="info" muted={!summary?.unreviewed} />
      <StatCard id="txtSecurityHigh" label="High Severity" value={formatInteger(summary?.high)} icon={<Icon as={AlertTriangle} />} tone="danger" muted={!summary?.high} />
      <StatCard id="txtSecurityMedium" label="Medium Severity" value={formatInteger(summary?.medium)} icon={<Icon as={ShieldCheck} />} tone="warning" muted={!summary?.medium} />
    </MetricBar>
  )
  //#endregion
}
