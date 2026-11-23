import { BookUser, Globe, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { Panel, StatBlocks } from '@app/components/workspace'
import type { DashboardCounts, DashboardStat } from '../../types/Dashboard.types'

const ICONS: Partial<Record<keyof DashboardCounts, AppIconComponent>> = {
  congregations: BookUser,
  religiousAwayNow: Globe,
}

export interface DashboardCongregationsProps {
  stats: DashboardStat[]
}

/** Religious Congregations (RC9): the congregations present in the diocese and their members away now, as a strip of count blocks in the style of Community And Operations. */
export function DashboardCongregations({ stats }: DashboardCongregationsProps) {
  //#region Render
  return (
    <Panel id="pnlDashboardCongregations" title="Religious Congregations" icon={<Icon as={BookUser} size="md" />}>
      <StatBlocks columns={4} items={stats.map((stat) => ({ id: `lnkStat${stat.key.charAt(0).toUpperCase()}${stat.key.slice(1)}`, label: stat.label, value: stat.value, to: stat.to, muted: stat.value === '0' || stat.value === '-', icon: <Icon as={ICONS[stat.key] ?? BookUser} size="sm" /> }))} />
    </Panel>
  )
  //#endregion
}
