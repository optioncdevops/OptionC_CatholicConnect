import { BookUser, Globe, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { Card, CardCell, MetricList, type MetricItem } from '@app/components/workspace'
import type { DashboardCounts, DashboardStat } from '../../types/Dashboard.types'

const ICONS: Partial<Record<keyof DashboardCounts, AppIconComponent>> = {
  congregations: BookUser,
  religiousAwayNow: Globe,
}

/** What `toDashboardStats` puts in place of a figure the API could not give. */
const NO_FIGURE = '-'

export interface DashboardCongregationsProps {
  stats: DashboardStat[]
}

/** Religious Congregations (RC9): the congregations present in the diocese and their members away now, as one group of metrics in the style of Community And Operations. */
export function DashboardCongregations({ stats }: DashboardCongregationsProps) {
  //#region Render
  const items: MetricItem[] = stats.map((stat) => ({
    key: stat.key,
    id: stat.to ? `lnkStat${stat.key.charAt(0).toUpperCase()}${stat.key.slice(1)}` : undefined,
    label: stat.label,
    icon: <Icon as={ICONS[stat.key] ?? BookUser} size="sm" />,
    display: stat.value === NO_FIGURE ? null : stat.value,
    zero: stat.value === '0',
    to: stat.to,
  }))
  return (
    <CardCell span="12">
      <Card id="crdDashboardCongregations" title="Religious Congregations">
        <MetricList id="lstDashboardCongregations" items={items} variant="tiles" />
      </Card>
    </CardCell>
  )
  //#endregion
}
