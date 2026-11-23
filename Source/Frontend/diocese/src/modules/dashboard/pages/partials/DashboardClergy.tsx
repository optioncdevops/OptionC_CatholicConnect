import { GraduationCap, UserRound, Users, UsersRound, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { Text } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import { CompositionBar, Panel } from '@app/components/workspace'
import type { DashboardBreakdown, DashboardCounts, DashboardStat } from '../../types/Dashboard.types'

const ICONS: Partial<Record<keyof DashboardCounts, AppIconComponent>> = {
  pastors: UserRound,
  religiousMen: Users,
  religiousWomen: UsersRound,
  seminarians: GraduationCap,
}

export interface DashboardClergyProps {
  stats: DashboardStat[]
  breakdown: DashboardBreakdown
}

/**
 * Clergy And Religious in one figure: a single proportional bar over four legend cells that carry each count and percent (Pastors opens its page), so the counts and
 * the distribution are not shown twice. With nobody recorded the bar is an empty track and one line says so.
 */
export function DashboardClergy({ stats, breakdown }: DashboardClergyProps) {
  //#region Render
  const to = (name: string) => stats.find((stat) => stat.label === name)
  return (
    <Panel id="pnlDashboardClergy" centered title="Clergy And Religious" icon={<Icon as={Users} size="md" />} actions={<Text tone="muted">{`${String(breakdown.total)} In Total`}</Text>}>
      <CompositionBar
        id="barDashboardClergy"
        label="Clergy And Religious Composition"
        items={breakdown.items.map((item) => {
          const stat = to(item.name)
          const key = stat?.key
          return { ...item, to: stat?.to, id: key ? `lnkStat${key.charAt(0).toUpperCase()}${key.slice(1)}` : undefined, icon: key ? <Icon as={ICONS[key] ?? Users} size="sm" /> : undefined }
        })}
      />
      {breakdown.total === 0 ? <Text tone="muted">No clergy or religious recorded yet. The bar fills in once they are added.</Text> : null}
    </Panel>
  )
  //#endregion
}
