import { BookOpen, Briefcase, Church, GraduationCap, HandHeart, House, Landmark, Map, UserRound, Users, UsersRound, type LucideIcon } from 'lucide-react'
import { StatPanel } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import type { DashboardCounts, DashboardStatGroup } from '../../types/Dashboard.types'

const STAT_ICONS: Record<keyof DashboardCounts, LucideIcon> = {
  parishes: Church,
  missionParishes: House,
  vicariates: Map,
  pastors: UserRound,
  staff: Briefcase,
  religiousMen: Users,
  religiousWomen: UsersRound,
  seminarians: GraduationCap,
  institutes: Landmark,
  ministryBodies: HandHeart,
  programs: BookOpen,
  families: House,
  members: Users,
}

export interface DashboardGlancePanelProps {
  groups: DashboardStatGroup[]
}

/** Every count of the diocese on one surface (the shared `StatPanel`), in groups; a row whose module exists opens it. */
export function DashboardGlancePanel({ groups }: DashboardGlancePanelProps) {
  //#region Render
  return (
    <StatPanel
      id="cardDashboardGlance"
      title="The People And Operations"
      description="More live counts across your diocese."
      groups={groups.map((group) => ({
        title: group.title,
        items: group.stats.map((stat) => ({ id: `lnkStat${stat.key.charAt(0).toUpperCase()}${stat.key.slice(1)}`, label: stat.label, value: stat.value, to: stat.to, muted: stat.value === '0' || stat.value === '-', icon: <Icon as={STAT_ICONS[stat.key]} size="sm" /> })),
      }))}
    />
  )
  //#endregion
}
