import { BookOpen, Briefcase, HandHeart, House, Layers, Users, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { Panel, StatBlocks } from '@app/components/workspace'
import type { DashboardCounts, DashboardStat } from '../../types/Dashboard.types'

const ICONS: Partial<Record<keyof DashboardCounts, AppIconComponent>> = {
  staff: Briefcase,
  members: Users,
  families: House,
  ministryBodies: HandHeart,
  programs: BookOpen,
}

export interface DashboardCommunityProps {
  stats: DashboardStat[]
}

/** Community And Operations: staff, members, families, ministry bodies and programs as one strip of count blocks across the panel; a block opens its page when the app has one. */
export function DashboardCommunity({ stats }: DashboardCommunityProps) {
  //#region Render
  return (
    <Panel id="pnlDashboardCommunity" title="Community And Operations" icon={<Icon as={Layers} size="md" />}>
      <StatBlocks columns={5} items={stats.map((stat) => ({ id: `lnkStat${stat.key.charAt(0).toUpperCase()}${stat.key.slice(1)}`, label: stat.label, value: stat.value, to: stat.to, muted: stat.value === '0' || stat.value === '-', icon: <Icon as={ICONS[stat.key] ?? Users} size="sm" /> }))} />
    </Panel>
  )
  //#endregion
}
