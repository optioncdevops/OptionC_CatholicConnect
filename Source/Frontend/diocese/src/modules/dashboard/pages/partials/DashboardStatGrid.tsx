import { BookOpen, BookUser, Briefcase, Church, GraduationCap, HandHeart, House, Landmark, Map, PlaneTakeoff, UserRound, Users, UsersRound, type LucideIcon } from 'lucide-react'
import { Grid, StatCard } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import type { DashboardCounts, DashboardStat } from '../../types/Dashboard.types'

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
  congregations: BookUser,
  religiousAwayNow: PlaneTakeoff,
}

export interface DashboardStatGridProps {
  stats: DashboardStat[]
}

/** The count cards of the dashboard (the shared `StatCard`): one card per figure of the diocese. */
export function DashboardStatGrid({ stats }: DashboardStatGridProps) {
  //#region Render
  return (
    <Grid cols={4}>
      {stats.map((stat) => (
        <StatCard key={stat.key} label={stat.label} value={stat.value} icon={<Icon as={STAT_ICONS[stat.key]} size="lg" />} />
      ))}
    </Grid>
  )
  //#endregion
}
