import { BookOpen, Briefcase, HandHeart, House, Users, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { Card, CardCell, MetricList, type MetricItem } from '@app/components/workspace'
import type { DashboardCounts, DashboardMetric } from '../../types/Dashboard.types'

const ICONS: Partial<Record<keyof DashboardCounts, AppIconComponent>> = { staff: Briefcase, members: Users, families: House, ministryBodies: HandHeart, programs: BookOpen }

export interface DashboardCommunityProps {
  metrics: DashboardMetric[]
  /** The Schools card is not shown, so this card takes the whole row. */
  wide: boolean
}

/**
 * Community And Operations: staff, members, families, ministry bodies and programs as one group of metrics. All five are always listed, so an administrator sees what the
 * system manages even when nothing is recorded: a zero says "None added yet" and a figure the system could not read says "Not available".
 */
export function DashboardCommunity({ metrics, wide }: DashboardCommunityProps) {
  //#region Render
  const allZero = metrics.every((metric) => metric.display !== null && metric.zero)
  const items: MetricItem[] = metrics.map((metric) => ({
    key: metric.key,
    id: metric.to ? `lnkStat${metric.key.charAt(0).toUpperCase()}${metric.key.slice(1)}` : undefined,
    label: metric.label,
    icon: ICONS[metric.key] ? <Icon as={ICONS[metric.key] ?? Users} size="sm" /> : undefined,
    display: metric.display,
    zero: metric.zero,
    to: metric.to,
  }))
  return (
    <CardCell span={wide ? '12' : '7'} stretch>
      <Card id="crdDashboardCommunity" title="Community and operations">
        <MetricList id="lstDashboardCommunity" items={items} note={allZero ? 'No community records added yet' : undefined} />
      </Card>
    </CardCell>
  )
  //#endregion
}