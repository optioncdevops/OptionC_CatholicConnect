import { Church, Landmark, Map, UserRound, type LucideIcon } from 'lucide-react'
import { Grid, StatCard } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import type { DashboardCounts } from '../../types/Dashboard.types'
import { toHeadlineStats } from '../../utils/dashboardUtils'

const ICONS: Partial<Record<keyof DashboardCounts, LucideIcon>> = { parishes: Church, pastors: UserRound, vicariates: Map, institutes: Landmark }
const TONES = ['primary', 'warning', 'info', 'primary'] as const

export interface DashboardHeadlineRowProps {
  counts: DashboardCounts
}

/** The four headline counts of the diocese as large tiles; a tile opens its module. */
export function DashboardHeadlineRow({ counts }: DashboardHeadlineRowProps) {
  //#region Render
  return (
    <Grid cols="kpi" gap={4}>
      {toHeadlineStats(counts).map((stat, index) => (
        <StatCard key={stat.key} id={`lnkStat${stat.key.charAt(0).toUpperCase()}${stat.key.slice(1)}`} label={stat.label} value={stat.value} to={stat.to} muted={stat.value === '0' || stat.value === '-'} hint={stat.value === '0' ? 'None yet. Add the first one.' : undefined} tone={TONES[index]} icon={<Icon as={ICONS[stat.key] ?? Church} size="md" />} />
      ))}
    </Grid>
  )
  //#endregion
}
